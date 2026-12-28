#!/usr/bin/env bash
# Checks what the Stage Manager chart grants without a cluster: the operator's ClusterRole only watches
# Performances, Productions and Understudies, reads three named custom resource definitions and records events, and everything it
# does for a Performance or a Production (Secrets, ConfigMaps, workloads, certificates, databases, routes, metrics) is
# granted by a Role and RoleBinding rendered in the managed namespaces only (the release namespace by default). Needs helm on the path. CI runs it in the "Stage Manager" job of build.yml.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
chart="$root/Source/Helm/showrunner-operator"
role_template="templates/managed-namespaces-role.yaml"

fail() { echo "FAILED: $*" >&2; exit 1; }

# The resources of every rule of the ClusterRole, sorted and unique.
cluster_resources="$(helm template stage-manager "$chart" --namespace stage-manager --show-only templates/clusterrole.yaml \
  | awk '/^[[:space:]]*resources:/ { sub(/^[^[]*\[/, ""); sub(/\].*$/, ""); gsub(/[" ]/, ""); n = split($0, r, ","); for (i = 1; i <= n; i++) print r[i] }' \
  | sort -u | tr '\n' ' ')"
test "$cluster_resources" = "controlrooms controlrooms/finalizers controlrooms/status customresourcedefinitions events performances performances/finalizers performances/status productions productions/finalizers productions/status understudies understudies/finalizers understudies/status " \
  || fail "the ClusterRole grants more than Performances, Productions, Understudies, ControlRooms, definitions and events; grant it in the managed-namespaces Role instead (got: $cluster_resources)"

# Custom resource definitions may only be read, and only the three that tell whether cert-manager and Percona are installed.
definitions="$(helm template stage-manager "$chart" --namespace stage-manager --show-only templates/clusterrole.yaml \
  | grep -A7 -E '^[[:space:]]*resources: \["customresourcedefinitions"\]$')"
grep -qE '^[[:space:]]*verbs: \["get"\]$' <<<"$definitions" || fail "the ClusterRole grants more than get on custom resource definitions"
test "$(grep -cE '^[[:space:]]*- (certificates\.cert-manager\.io|issuers\.cert-manager\.io|perconaservermongodbs\.psmdb\.percona\.com)$' <<<"$definitions")" = "3" \
  || fail "the ClusterRole does not limit custom resource definitions to cert-manager's and Percona's"

# The namespaces the Roles and RoleBindings are rendered in, sorted and unique.
role_namespaces() {
  helm template stage-manager "$chart" --namespace stage-manager --show-only "$role_template" "$@" \
    | awk '/^kind:/ { kind = $2 } /^  namespace:/ && (kind == "Role" || kind == "RoleBinding") { print kind ":" $2 }' \
    | sort -u | tr '\n' ' '
}

default_namespaces="$(role_namespaces)"
test "$default_namespaces" = "Role:stage-manager RoleBinding:stage-manager " \
  || fail "by default the managed-namespaces Role is not in the release namespace only (got: $default_namespaces)"

listed_namespaces="$(role_namespaces --set 'managedNamespaces={apps,studio-apps,apps}')"
test "$listed_namespaces" = "Role:apps Role:studio-apps RoleBinding:apps RoleBinding:studio-apps " \
  || fail "the managed-namespaces Role is not in exactly the managed namespaces (got: $listed_namespaces)"

# The Role grants only what the operator does with Secrets: it reads and writes the ones it names, and deletes the
# Secret of the signed hop when a Performance no longer sets rehearsals. It never lists or watches them.
role="$(helm template stage-manager "$chart" --namespace stage-manager --show-only "$role_template")"
grep -A2 -E '^[[:space:]]*resources: \["secrets"\]$' <<<"$role" | grep -E '^[[:space:]]*verbs: \["get", "create", "update", "delete"\]$' >/dev/null \
  || fail "the Role grants other verbs on Secrets than get, create, update and delete"

# The Role may create and update the backup CronJobs of an Understudy and list its jobs, and may never delete them.
grep -A2 -E '^[[:space:]]*resources: \["cronjobs"\]$' <<<"$role" | grep -E '^[[:space:]]*verbs: \["get", "create", "update"\]$' >/dev/null \
  || fail "the Role grants other verbs on CronJobs than get, create and update"
grep -A2 -E '^[[:space:]]*resources: \["jobs"\]$' <<<"$role" | grep -E '^[[:space:]]*verbs: \["get", "list", "create"\]$' >/dev/null \
  || fail "the Role grants other verbs on Jobs than get, list and create"

# What only a control room uses is granted when control rooms are on, and not otherwise. Each rule is one line: resources and verbs.
rules_of() {
  helm template stage-manager "$chart" --namespace stage-manager --show-only "$role_template" "$@" \
    | awk '/^[[:space:]]*resources:/ { sub(/^[[:space:]]*resources: /, ""); resources = $0 } /^[[:space:]]*verbs:/ { sub(/^[[:space:]]*verbs: /, ""); print resources " " $0 }'
}
control_room_rules='["statefulsets"] ["list"]
["pods"] ["get", "list", "delete"]
["pods/log"] ["get"]
["pods/exec"] ["create"]
["events"] ["get", "list"]
["deployments", "statefulsets"] ["patch"]
["configmaps"] ["patch"]
["controlroomgrants"] ["get", "list", "watch", "create", "update", "patch", "delete"]
["controlroomgrants/status"] ["get", "update", "patch"]
["controlroomgrants/finalizers"] ["update"]'
rules_off="$(rules_of)"
rules_on="$(rules_of --set controlRooms.enabled=true)"
added="$(grep -vxF -f <(printf '%s\n' "$rules_off") <<<"$rules_on" || true)"
test "$added" = "$control_room_rules" || fail "turning control rooms on does not add exactly the control room rules (got: $added)"
removed="$(grep -vxF -f <(printf '%s\n' "$rules_on") <<<"$rules_off" || true)"
test -z "$removed" || fail "turning control rooms on takes away rules (got: $removed)"
test "$(rules_of --set-string controlRooms.enabled=false)" = "$rules_off" || fail "controlRooms.enabled given as the text \"false\" grants the control room rules"
# The watchdog publishes whether identity is deployed, so listing deployments does not depend on control rooms.
grep -qxF '["deployments"] ["list"]' <<<"$rules_off" || fail "the operator may not list deployments while control rooms are off"

# The RoleBinding names the operator's service account in the release namespace.
binding="$(helm template stage-manager "$chart" --namespace stage-manager --show-only "$role_template" --set 'managedNamespaces={apps}')"
grep -A2 -E '^[[:space:]]*- kind: ServiceAccount$' <<<"$binding" | grep -E '^[[:space:]]*namespace: stage-manager$' >/dev/null \
  || fail "the RoleBinding does not bind the service account of the release namespace"

# The watchdog is off by default: nothing of the job is rendered, and the operator is told nothing about it. The operator's own Role for the CronJob is
# rendered anyway, because turning the watchdog off must not take away the right to remove what the operator created.
test "$(helm template stage-manager "$chart" --namespace stage-manager | grep -c -E 'component: watchdog$|Watchdog__')" = "0" \
  || fail "the watchdog is rendered although it is off"
helm template stage-manager "$chart" --namespace stage-manager | grep -q 'component: watchdog-operator' \
  || fail "the operator has no Role for the watchdog CronJob while the watchdog is off, so it could not remove one"

# When it is on, the job's service account may only read the cluster. Every verb of its ClusterRole is get or list.
watchdog_cluster_role="$(helm template stage-manager "$chart" --namespace stage-manager --set watchdog.enabled=true --show-only templates/watchdog.yaml \
  | awk '/^kind: ClusterRole$/ { on = 1; next } /^kind:/ { on = 0 } on')"
test -n "$watchdog_cluster_role" || fail "the watchdog renders no ClusterRole for its job"
while read -r verbs; do
  case "$verbs" in
    'verbs: ["get", "list"]' | 'verbs: ["get"]' | 'verbs: ["list"]') ;;
    *) fail "the ClusterRole of the watchdog job grants more than get and list (got: $verbs)" ;;
  esac
done < <(grep -E '^[[:space:]]*verbs:' <<<"$watchdog_cluster_role" | sed -E 's/^[[:space:]]+//')

# nodes/proxy, the one broad read, is granted only when the check that needs it is on.
watchdog_role_for() {
  helm template stage-manager "$chart" --namespace stage-manager --set watchdog.enabled=true "$@" --show-only templates/watchdog.yaml \
    | awk '/^kind: ClusterRole$/ { on = 1; next } /^kind:/ { on = 0 } on'
}
grep -q 'nodes/proxy' <<<"$(watchdog_role_for)" || fail "the volumes check is on by default but nodes/proxy is not granted for it"
if grep -q 'nodes/proxy' <<<"$(watchdog_role_for --set 'watchdog.checks={pods,nodes}')"; then
  fail "nodes/proxy is granted although the volumes check is off"
fi
if ! grep -q 'nodes/proxy' <<<"$(watchdog_role_for --set 'watchdog.checks={pods,node-resources}')"; then
  fail "the node-resources check reads the kubelet but nodes/proxy is not granted for it"
fi

# The job writes only its own ConfigMap by name (creating needs no name), never a Secret, and the operator's ClusterRole is untouched by all of this.
watchdog_namespaced="$(helm template stage-manager "$chart" --namespace stage-manager --set watchdog.enabled=true --show-only templates/watchdog.yaml)"
if grep -q 'secrets' <<<"$watchdog_namespaced"; then
  fail "the watchdog is granted access to Secrets"
fi
grep -q 'resourceNames: \["showrunner-watchdog-state"\]' <<<"$watchdog_namespaced" || fail "the job may write ConfigMaps other than its own"

echo "The chart grants the operator access only in the managed namespaces, and the watchdog only what it reads."
