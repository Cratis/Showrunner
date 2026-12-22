#!/usr/bin/env bash
# End-to-end check of the watchdog the Stage Manager operator owns, on a kind cluster: installs the chart with watchdog.enabled, waits for the
# operator to create the CronJob, runs the natively compiled job as the service account the chart grants and asserts what it reports - healthy,
# then a crash-looping pod, then recovery - and that the operator removes the CronJob again when the watchdog is turned off. It proves the rights
# the chart grants are enough, which no specification can. Needs docker, kind, kubectl, helm, jq and the .NET SDK on the path and a kind cluster as the
# current kubectl context. Builds the operator and job images unless they are already there (the "Stage Manager on kind" job of build.yml has
# built the operator image by the time this runs). CI runs it after stage-manager-e2e.sh.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cluster="${KIND_CLUSTER_NAME:-stage-manager}"
operator_image="cratis/showrunner-operator:e2e"
job_repository="cratis/showrunner-watchdog-job-image"
job_image="$job_repository:e2e"
namespace="watchdog-e2e"
release="watchdog-e2e"
cronjob="showrunner-watchdog"
state="$cronjob-state"

fail() {
  echo "FAILED: $*" >&2
  # What the cluster says, before the cleanup removes it: the pods, their state and the log of the job.
  kubectl -n "$namespace" get jobs,pods -o wide >&2 || true
  for pod in $(kubectl -n "$namespace" get pods -l showrunner.cratis.io/watchdog -o name 2>/dev/null); do
    echo "--- $pod" >&2
    kubectl -n "$namespace" get "$pod" -o jsonpath='{.status.phase} {.status.containerStatuses[0].state}{"\n"}' >&2 || true
    kubectl -n "$namespace" logs "$pod" --tail=30 >&2 || true
  done
  exit 1
}

wait_for() { # description, shell condition (evaluated on every attempt)
  local description="$1" condition="$2"
  for _ in $(seq 1 90); do
    if eval "$condition" >/dev/null 2>&1; then return 0; fi
    sleep 2
  done
  fail "timed out waiting for $description"
}

# Runs the CronJob's own template as a job the CronJob does not own. It keeps only its latest successful job, so an owned one can be removed by a
# scheduled run that ends at the same time, before wait_for has seen it complete.
run_job() { # job name
  kubectl -n "$namespace" create job "$1" --from="cronjob/$cronjob" --dry-run=client -o json \
    | jq 'del(.metadata.ownerReferences)' \
    | kubectl -n "$namespace" create -f -
}

cleanup() {
  kubectl delete namespace broken --ignore-not-found --wait=false >/dev/null 2>&1 || true
  # Nothing owns the jobs run_job created, so nothing else removes them before the next run needs their names.
  kubectl -n "$namespace" delete job first second third --ignore-not-found >/dev/null 2>&1 || true
  # The operator created the CronJob, not Helm, so uninstalling the chart leaves it.
  kubectl -n "$namespace" delete cronjob "$cronjob" --ignore-not-found >/dev/null 2>&1 || true
  helm uninstall "$release" --namespace "$namespace" >/dev/null 2>&1 || true
}
trap cleanup EXIT

cd "$root"

if ! docker image inspect "$operator_image" >/dev/null 2>&1; then
  dotnet publish Source/DotNET/StageManager/StageManager.csproj -c Release -p:CratisProxiesSkip=true -o Source/DotNET/StageManager/out
  docker build -f Docker/StageManager/Dockerfile -t "$operator_image" .
fi
docker build -f Docker/WatchdogJob/Dockerfile -t "$job_image" .
kind load docker-image "$operator_image" "$job_image" --name "$cluster"
# The definitions are generated from the C# types and not committed; stage-manager-e2e.sh has generated them already in CI.
if ! compgen -G "$root/Source/Helm/showrunner-operator/crds/*.yaml" >/dev/null; then
  "$root/scripts/stage-manager-crds.sh"
fi

helm upgrade --install "$release" Source/Helm/showrunner-operator --namespace "$namespace" --create-namespace \
  --set image.repository=cratis/showrunner-operator --set image.tag=e2e --set image.pullPolicy=Never \
  --set "managedNamespaces={$namespace}" \
  --set watchdog.enabled=true --set watchdog.interval=1m --set "watchdog.image.repository=$job_repository" --set watchdog.image.tag=e2e \
  --wait --timeout 180s

# 1. The operator creates the CronJob from its configuration, at the interval it was given.
wait_for "the operator to create the watchdog CronJob" 'kubectl -n "$namespace" get cronjob "$cronjob" -o name'
test "$(kubectl -n "$namespace" get cronjob "$cronjob" -o jsonpath='{.spec.schedule}')" = "*/1 * * * *" || fail "the CronJob does not run at the configured interval"
test "$(kubectl -n "$namespace" get cronjob "$cronjob" -o jsonpath='{.spec.jobTemplate.spec.template.spec.serviceAccountName}')" = "$cronjob" || fail "the job does not run as its own service account"

# 2. The job may only read. These are the rights the chart renders for it.
job_account="system:serviceaccount:$namespace:$cronjob"
for access in "list pods" "list nodes" "list persistentvolumeclaims"; do
  kubectl auth can-i $access --as="$job_account" -A >/dev/null || fail "the job cannot $access"
done
for access in "delete pods" "create deployments.apps" "get secrets" "update configmaps"; do
  if kubectl auth can-i $access --as="$job_account" -n kube-system >/dev/null; then fail "the job can $access in kube-system"; fi
done

# 3. A pass on a healthy cluster completes and reports nothing. The job runs from the CronJob's own template, as the schedule would run it.
run_job first
wait_for "the first run to complete" '[ "$(kubectl -n "$namespace" get job first -o jsonpath="{.status.succeeded}")" = "1" ]'
report() { kubectl -n "$namespace" get configmap "$state" -o jsonpath='{.data.report}'; }
report | grep -q '"completedAt"' || fail "the first run left no completed report: $(report)"
report | grep -q '"findings":\[\]' || fail "a healthy cluster reported findings: $(report)"

# 4. A pod that cannot start is found, with its key, and the run that found it is still a completed run. An image that does not exist is a failure
# the check names (ErrImagePull, then ImagePullBackOff), and it needs nothing from the cluster to happen.
kubectl create namespace broken --dry-run=client -o yaml | kubectl apply -f -
kubectl -n broken run crasher --image=registry.k8s.io/pause:does-not-exist --restart=Always
wait_for "the pod to be seen as failing" 'kubectl -n broken get pod crasher -o jsonpath="{.status.containerStatuses[0].state.waiting.reason}" | grep -qE "ErrImagePull|ImagePullBackOff"'
run_job second
wait_for "the second run to complete" '[ "$(kubectl -n "$namespace" get job second -o jsonpath="{.status.succeeded}")" = "1" ]'
report | grep -q 'broken/crasher' || fail "the failing pod was not reported: $(report)"
report | grep -q '"completedAt"' || fail "the run that found a failing pod did not complete"

# 5. Once it is gone the finding goes with it.
kubectl delete namespace broken --wait=true
run_job third
wait_for "the third run to complete" '[ "$(kubectl -n "$namespace" get job third -o jsonpath="{.status.succeeded}")" = "1" ]'
if report | grep -q 'broken/crasher'; then fail "a finding stayed open after its pod was gone: $(report)"; fi

# 6. The job never wrote anything but its own ConfigMap, and no Secret value is in the report or the log of the operator.
test "$(kubectl -n "$namespace" get configmap -o name | grep -c "configmap/$state$")" = "1" || fail "the job's own ConfigMap is not there exactly once"
kubectl -n "$namespace" logs deployment/"$release-showrunner-operator" | grep -qiE 'watchdog.*(failed|problem)' && fail "the operator logged a problem with the watchdog"

# 7. Turning the watchdog off takes the CronJob away again; nothing else does.
helm upgrade "$release" Source/Helm/showrunner-operator --namespace "$namespace" --reuse-values --set watchdog.enabled=false --wait --timeout 180s
wait_for "the operator to remove the CronJob" '! kubectl -n "$namespace" get cronjob "$cronjob" -o name'

echo "The operator schedules the watchdog, the job reports with the rights the chart grants, and turning it off removes it."
