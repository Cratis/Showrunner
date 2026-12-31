#!/usr/bin/env bash
# Checks what the Stage Manager chart grants without a cluster: the operator's ClusterRole only watches
# Performances, Productions and Understudies, reads three named custom resource definitions and records events, and everything it
# does for a Performance or a Production (Secrets, ConfigMaps, workloads, certificates, databases, routes, metrics) is
# granted by a Role and RoleBinding rendered in the managed namespaces only (the release namespace by default). Needs helm on the path. CI runs it in the "Stage Manager" job of build.yml.
# With --self-test it plants faults in the rendered control room rights instead, and fails unless every one is found.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
chart="$root/Source/Helm/showrunner-operator"
role_template="templates/managed-namespaces-role.yaml"

fail() { echo "FAILED: $*" >&2; exit 1; }
command -v helm >/dev/null || { echo "NOT RUN: helm is not on the path" >&2; exit 2; }

# The resources of every rule of the ClusterRole, sorted and unique.
cluster_resources="$(helm template stage-manager "$chart" --namespace stage-manager --show-only templates/clusterrole.yaml \
  | awk '/^[[:space:]]*resources:/ { sub(/^[^[]*\[/, ""); sub(/\].*$/, ""); gsub(/[" ]/, ""); n = split($0, r, ","); for (i = 1; i <= n; i++) print r[i] }' \
  | sort -u | tr '\n' ' ')"
test "$cluster_resources" = "controlroomgrants controlroomgrants/finalizers controlroomgrants/status controlrooms controlrooms/finalizers controlrooms/status customresourcedefinitions events performances performances/finalizers performances/status productions productions/finalizers productions/status understudies understudies/finalizers understudies/status " \
  || fail "the ClusterRole grants more than Performances, Productions, Understudies, ControlRooms, their grants, definitions and events; grant it in the managed-namespaces Role instead (got: $cluster_resources)"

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

# What only a control room uses is granted while control rooms are on, and not otherwise. Rights are compared one by one (namespace, API group,
# resource, verb), so a right that is granted by a rule of its own, or together with others, is found all the same.
control_room_rights='core pods get list delete
core pods/log get
core pods/exec create
core events get list
core configmaps patch
apps deployments patch
apps statefulsets list patch
showrunner.cratis.io controlroomgrants get list watch create update patch delete
showrunner.cratis.io controlroomgrants/status get update patch
showrunner.cratis.io controlroomgrants/finalizers update'

render_role() {
  helm template stage-manager "$chart" --namespace stage-manager --show-only "$role_template" "$@"
}

# Reads rendered Roles and prints one line per right, sorted. It reads only the form the chart uses: three lines to a rule, each with its values in one
# pair of brackets. Anything else under rules, or a wildcard, is an error and not skipped.
rights_of() {
  awk '
    function values(line) { sub(/^[^[]*\[/, "", line); sub(/\][[:space:]]*$/, "", line); gsub(/""/, "core", line); gsub(/[" ]/, "", line); return line }
    function refuse(why) { print "a rule cannot be checked (" why "): " $0 > "/dev/stderr"; refused = 1; exit 1 }
    /^---/ { if (expected == 2 || expected == 3) refuse("the rule before it is not complete"); kind = ""; namespace = ""; rules = 0; expected = 0; next }
    /^[[:space:]]*(#|$)/ { next }
    /^kind: / { kind = $2; if (kind != "Role" && kind != "RoleBinding") refuse("not a Role or a RoleBinding") }
    /^  namespace: / && !rules { namespace = $2 }
    /^rules:[[:space:]]*$/ { if (kind != "Role" || namespace == "") refuse("rules before kind and namespace"); rules = 1; expected = 1; next }
    /^[^[:space:]-]/ && kind == "Role" && $0 !~ /^(apiVersion|kind|metadata):/ { refuse("not a field of the Roles of the chart") }
    !rules { next }
    $0 !~ /\[("[^"*]*")(, *"[^"*]*")*\][[:space:]]*$/ { refuse("not a list of values in one pair of brackets") }
    expected == 1 && /^  - apiGroups: \[/ { groups = values($0); expected = 2; next }
    expected == 2 && /^    resources: \[/ { resources = values($0); expected = 3; next }
    expected == 3 && /^    verbs: \[/ {
      g = split(groups, group, ","); r = split(resources, resource, ","); v = split(values($0), verb, ",")
      for (i = 1; i <= g; i++) for (j = 1; j <= r; j++) for (k = 1; k <= v; k++) print namespace, group[i], resource[j], verb[k]
      expected = 1; next
    }
    { refuse("not apiGroups, resources and verbs in that order") }
    END { if (!refused && (expected == 2 || expected == 3)) { print "a rule cannot be checked: the last one is not complete" > "/dev/stderr"; exit 1 } }' | sort -u
}

expected_control_room_rights() {
  local namespace group resource verbs verb
  for namespace in $control_room_namespaces; do
    while read -r group resource verbs; do
      for verb in $verbs; do echo "$namespace $group $resource $verb"; done
    done <<<"$control_room_rights"
  done | sort -u
}

# Says what is wrong with Roles rendered with control rooms off ($1) and on ($2) for the namespaces in control_room_namespaces. Says nothing when they are right.
control_room_problems() {
  local off on expected namespace
  off="$(rights_of <<<"$1")" || { echo "the Role with control rooms off cannot be read"; return; }
  on="$(rights_of <<<"$2")" || { echo "the Role with control rooms on cannot be read"; return; }
  expected="$(expected_control_room_rights)"
  comm -12 <(echo "$off") <(echo "$expected") | sed 's/^/granted while control rooms are off: /'
  comm -23 <(echo "$expected") <(echo "$on") | sed 's/^/not granted while control rooms are on: /'
  comm -13 <(printf '%s\n%s\n' "$off" "$expected" | sort -u) <(echo "$on") | sed 's/^/granted with control rooms but not a known control room right: /'
  comm -23 <(echo "$off") <(echo "$on") | sed 's/^/taken away by turning control rooms on: /'
  # The watchdog publishes whether identity is deployed, so listing deployments does not depend on control rooms.
  for namespace in $control_room_namespaces; do
    comm -13 <(echo "$off") <(echo "$namespace apps deployments list") | sed 's/^/not granted while control rooms are off: /'
  done
}

default_off="$(render_role)"
default_on="$(render_role --set controlRooms.enabled=true)"
role_off="$(render_role --set 'managedNamespaces={apps,studio-apps}')"
role_on="$(render_role --set 'managedNamespaces={apps,studio-apps}' --set controlRooms.enabled=true)"

# Plants faults in the rendered Roles; every one has to be found.
if [[ "${1:-}" == "--self-test" ]]; then
  # Adds a rule to every Role ($1: rendered Roles, $2: API groups as they stand between the brackets, $3: resource, $4: verb).
  plant() {
    local line
    while IFS= read -r line; do
      printf '%s\n' "$line"
      if [[ "$line" == "rules:" ]]; then printf '  - apiGroups: [%s]\n    resources: ["%s"]\n    verbs: ["%s"]\n' "$2" "$3" "$4"; fi
    done <<<"$1"
  }
  control_room_namespaces="apps studio-apps"
  expect() {
    local problems
    problems="$(control_room_problems "$2" "$3")"
    grep -qF -- "$1" <<<"$problems" || fail "self-test: a planted fault was not found: $1 (got: $problems)"
  }
  expect "granted while control rooms are off: apps core pods delete" "$(plant "$role_off" '""' pods delete)" "$role_on"
  expect "granted while control rooms are off: apps core pods/exec create" "$role_on" "$role_on"
  expect "not granted while control rooms are on: studio-apps core pods/exec create" "$role_off" "$role_off"
  expect "not a known control room right: apps core nodes get" "$role_off" "$(plant "$role_on" '""' nodes get)"
  expect "taken away by turning control rooms on: apps core nodes get" "$(plant "$role_off" '""' nodes get)" "$role_on"
  expect "not granted while control rooms are off: apps apps deployments list" "$(sed '/resources: \["deployments"\]/{n;s/"list"/"get"/;}' <<<"$role_off")" "$role_on"
  expect "the Role with control rooms off cannot be read" "$(plant "$role_off" '""' pods '*')" "$role_on"
  expect "granted while control rooms are off: apps core pods delete" "$(plant "$role_off" '"", "apps"' pods delete)" "$role_on"
  quoted_keys="$(plant "$role_off" '""' pods delete)"
  expect "the Role with control rooms off cannot be read" "${quoted_keys//verbs:/\"verbs\":}" "$role_on"
  control_room_namespaces="stage-manager"
  expect "granted while control rooms are off: stage-manager core pods delete" "$(plant "$default_off" '""' pods delete)" "$default_on"
  echo "Every planted fault in the control room rights was found."
  exit 0
fi

control_room_namespaces="stage-manager"
problems="$(control_room_problems "$default_off" "$default_on")"
test -z "$problems" || fail "the control room rights in the release namespace are wrong: $problems"
control_room_namespaces="apps studio-apps"
problems="$(control_room_problems "$role_off" "$role_on")"
test -z "$problems" || fail "the control room rights are wrong: $problems"

# The operator reads the setting with surrounding spaces and in any case, so the chart has to, and what it tells the operator has to match the rights.
for value in true True ' true ' false False ' false ' ''; do
  deployment="$(helm template stage-manager "$chart" --namespace stage-manager --set-string "controlRooms.enabled=$value" --show-only templates/deployment.yaml)"
  setting="$(awk '/name: ControlRooms__Enabled/ { getline; print $2 }' <<<"$deployment")"
  role="$(render_role --set-string "controlRooms.enabled=$value")"
  case "$value" in *[Tt]rue*) expected_setting='"true"'; expected_role="$default_on" ;; *) expected_setting='"false"'; expected_role="$default_off" ;; esac
  test "$setting" = "$expected_setting" || fail "controlRooms.enabled \"$value\" tells the operator $setting instead of $expected_setting"
  test "$role" = "$expected_role" || fail "controlRooms.enabled \"$value\" does not grant the rights that go with $expected_setting"
done
if refusal="$(render_role --set-string controlRooms.enabled=tru 2>&1)"; then
  fail "controlRooms.enabled \"tru\" is accepted"
fi
grep -qF 'it has to be true or false' <<<"$refusal" || fail "controlRooms.enabled \"tru\" is refused without saying why (got: $refusal)"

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

# The operator does not elect a leader, so the chart may never run more than one.
for replicas in 0 1; do
  grep -qx "  replicas: $replicas" <<<"$(helm template stage-manager "$chart" --namespace stage-manager --set replicaCount=$replicas --show-only templates/deployment.yaml)" \
    || fail "replicaCount $replicas does not reach the operator's Deployment"
done
if refusal="$(helm template stage-manager "$chart" --namespace stage-manager --set replicaCount=2 2>&1)"; then
  fail "the chart accepts more than one operator replica"
fi
grep -qx '      maxSurge: 0' <<<"$(helm template stage-manager "$chart" --namespace stage-manager --show-only templates/deployment.yaml)" \
  || fail "an upgrade may create the new operator before the old one is told to stop"
grep -q 'replicaCount is 2' <<<"$refusal" || fail "the chart does not say why it refuses two replicas (got: $refusal)"

echo "The chart grants the operator access only in the managed namespaces, and the watchdog only what it reads."
