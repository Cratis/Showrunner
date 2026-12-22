---
title: Install the operator
description: Install the Stage Manager Helm chart and its prerequisites, configure secret-provider identities and review the operator's Kubernetes permissions.
---

**If a Pulumi program deploys your cluster, install the operator with the [`StageManagerOperator` component](./pulumi.md#install-the-operator), not with a `Helm.V3.Release` of your own.** The component wraps this chart, so one version drives the chart and the operator, Understudy and watchdog image tags, and the managed namespaces, the optional Percona operator and image mirrors are typed arguments. The rest of this page is the non-Pulumi path: raw Helm, which is also the reference for every chart value the component passes through.

The operator is published as a container image, `cratis/showrunner-operator-image`, and as a Helm chart, `cratis/showrunner-operator`, of the same version, so a chart always installs the operator it was released with. They live in separate repositories because a registry keeps one artifact per tag: a chart pushed under the image's tag would replace the image.

Before installing, have Helm available and access to the target Kubernetes cluster with permission to install cluster-scoped CRDs and RBAC, as well as the operator's namespaced resources. If your environment uses Azure Key Vault or HashiCorp Vault, prepare the operator's identity and provider access using the chart values below.

The chart installs the custom resource definitions from its `crds` folder, the operator Deployment and its permissions. Helm installs CRDs once and does not upgrade them, so apply the `crds` folder of a new chart yourself when you upgrade.

```shell
helm install stage-manager oci://registry-1.docker.io/cratis/showrunner-operator \
  --namespace stage-manager --create-namespace \
  --set 'managedNamespaces={apps}'
```

List in `managedNamespaces` every namespace you create Performances, Productions or Understudies in, and create those namespaces before installing. The operator can read and write Secrets, ConfigMaps and the workloads of a Performance, a Production or an Understudy only there; a resource in any other namespace cannot be prepared. Leave the list empty to manage resources in the release namespace only.

After installation, use your cluster's inspection tools to check that the CRDs are present and the operator Deployment is available. These are installation checks; they do not establish that an application is ready.

## Enable ControlRoom (optional)

New installs and upgrades leave `ControlRoom` resources inactive by default, including resources that already exist. To use [ControlRoom](./control-room.md#enable-controlroom-in-stage-manager), set `controlRoom.enabled: true` in the operator chart values, or pass `--set controlRoom.enabled=true` when installing or upgrading the chart.

## Prerequisites of Productions

Performances need nothing more. A [Production](./production.md) relies on operators the chart does not install:

- **cert-manager**, for Chronicle's TLS certificate. Every Production needs it.
- **The Percona Operator for MongoDB**, for a Production with `database.mode: Managed`. A Production on an external database does not need it.

Install them in the cluster before creating a Production. A Production whose cluster lacks one is `Blocked` with a condition naming it, and nothing is applied.

Next, prepare the [environment and secrets](./environments-and-secrets.md) the operator will resolve. Then choose either [an application image with a Performance](./performance.md) or [a published Stage application](./published-stage-applications.md).

## Values

Every value is documented in the chart's `values.yaml` and listed in [Helm values](./helm-values.md), with the Pulumi argument that sets it. The ones most installs touch:

| Value | What it does |
| --- | --- |
| `image.tag` | The operator version. Defaults to the version of the chart |
| `managedNamespaces` | The namespaces the operator manages Performances, Productions and Understudies in, and so the only namespaces where it may read and write Secrets and workloads. Defaults to the release namespace |
| `understudy.image` | The image of the jobs an Understudy schedules. The tag defaults to the version of the chart |
| `watchdog.enabled` | Turns on the operator's [watchdog](./watchdog.md). Off by default; its other settings are under `watchdog` |
| `metrics.port` | The port of the Prometheus metrics at `/metrics`. Defaults to 9090; `0` turns them off |
| `replicaCount` | The number of operator replicas. Defaults to 1. See [how Stage Manager works](./how-stage-manager-works.md#one-replica) |
| `environments.azureKeyVault.workloadIdentity` | Gives the operator an Azure workload identity so it can read Azure Key Vault secrets |
| `environments.hashiCorpVault.kubernetesRole` | The role the operator logs in to HashiCorp Vault's Kubernetes auth method with |
| `environments.hashiCorpVault.tokenSecretName` | A Secret with a Vault token, for clusters without Kubernetes auth. Prefer Kubernetes auth |
| `resources`, `podSecurityContext`, `securityContext` | Resources and the security context; the defaults run as non-root with a read-only file system |

## What the operator may do

The chart's ClusterRole lets the operator do only this across the cluster:

- Performances, Productions and Understudies: get, list, watch, update and patch; their status: get, update and patch; and their finalizers: update.
- Custom resource definitions: get, only `certificates.cert-manager.io`, `issuers.cert-manager.io` and `perconaservermongodbs.psmdb.percona.com`, to tell whether cert-manager and the Percona operator are installed.
- Events: create and patch.

Everything else is granted by a Role in each namespace in `managedNamespaces`, and nowhere else:

- ConfigMaps, ServiceAccounts, Roles and RoleBindings: get, create and update.
- Secrets: get, create, update and delete. It deletes only the Secret of the signed hop, `<name>-forwarded-identity`, when a Performance no longer sets rehearsals. It never lists or watches them.
- Services and Deployments: get, create and update. Ingresses: also delete, only for a Performance whose lifetime ended.
- StatefulSets: get, create and update, for Chronicle and the managed Neo4j of a Production.
- cert-manager Issuers and Certificates, and Percona `PerconaServerMongoDB` resources: get, create and update, for Productions.
- NetworkPolicies: get, create, update and delete, for published Stage applications and the egress rules of an application. A policy whose rules were removed is deleted.
- CronJobs: get, create and update. Jobs: get, list and create. These are for Understudies.
- Pod metrics (`metrics.k8s.io`): list, to report CPU and memory usage. Without metrics-server the usage is reported as not measured.

Two more Roles are in the release namespace only:

- **Leases**: get, list, watch, create, update and patch. The operator's code does not turn leader election on, see [how Stage Manager works](./how-stage-manager-works.md#one-replica).
- **The watchdog**: CronJobs get, create, update and delete, and ConfigMaps get, create and update. The Role is rendered whether or not the watchdog is on, so that the operator can remove the CronJob it created when the watchdog is turned off.

The operator deletes nothing but the Ingress of an expired Performance, the Secret of a signed hop that is removed, a network policy that is no longer asked for and the watchdog's CronJob. Everything a Performance, Production or Understudy creates carries an owner reference to it, so deleting it removes them; the volumes of a Production's managed database and graph are kept, and so are the backups of an Understudy.
