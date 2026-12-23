---
title: Helm values
description: Reference for every value of the Stage Manager operator chart, with its default, what it does and the Pulumi argument of StageManagerOperator that sets it.
---

This is the reference for the values of the `cratis/showrunner-operator` chart. The chart's own `values.yaml` is the source, and every value is commented there. To install the chart, see [installing the operator](./install.md). A Pulumi program sets these values through the [`StageManagerOperator` component](./pulumi.md#install-the-operator).

The last column names the `StageManagerOperatorArgs` property that writes the value. A value with `Values` in that column has no argument of its own. Set it through `Values`, a dictionary that is merged over what the component renders, key by key for maps and replaced for everything else. `Version` is required by the component, and it sets the tag of all three image values.

## Images and jobs

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `image.repository` | `cratis/showrunner-operator-image` | The operator image | `OperatorImageRepository` |
| `image.tag` | empty | Overrides the tag. Empty uses the chart's `appVersion` | `Version` |
| `image.pullPolicy` | `IfNotPresent` | The pull policy | `Values` |
| `understudy.image.repository` | `cratis/showrunner-understudy-image` | The image of the jobs an Understudy schedules to back up a Production: `mongodump` and the Understudy job runner | `UnderstudyImageRepository` |
| `understudy.image.tag` | empty | Overrides the tag. Empty uses the chart's `appVersion` | `Version` |
| `imagePullSecrets` | `[]` | Secrets that hold registry credentials for the operator image | `Values` |

## Watchdog

The watchdog is off unless enabled. What it checks and what it may do are in [Watch a cluster with the operator's watchdog](./watchdog.md).

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `watchdog.enabled` | `false` | The operator schedules the watchdog as a CronJob in its own namespace. In Pulumi, passing `Watchdog` turns it on, because `Enabled` defaults to `true` there | `Watchdog.Enabled` |
| `watchdog.interval` | `5m` | How often it looks: whole minutes up to 59 (`5m`) or whole hours up to 23 (`2h`) | `Watchdog.Interval` |
| `watchdog.image.repository` | `cratis/showrunner-watchdog-job-image` | The job image | `WatchdogJobImageRepository` |
| `watchdog.image.tag` | empty | The tag. Empty uses the version of the chart | `Version` |
| `watchdog.resourceName` | `showrunner-watchdog` | The name of the CronJob, its service account and the base name of its ConfigMaps | `Values` |
| `watchdog.name` | empty | The name its findings carry, which says which cluster they are about. Empty uses the release namespace | `Watchdog.Name` |
| `watchdog.checks` | `[]` | The checks it runs. Empty means pods, nodes, volumes and certificates. `public-urls` can be added and needs `publicUrls`. The operator refuses the checks of the watchdog that runs on the runtime | `Watchdog.Checks` |
| `watchdog.publicUrls` | `[]` | Public addresses the `public-urls` check calls | `Watchdog.PublicUrls` |
| `watchdog.reporting.production` | empty | The Production whose Chronicle is used, as `namespace/name` | `Watchdog.Reporting.ProductionNamespace` and `ProductionName` |
| `watchdog.reporting.eventStore` | empty | The event store whose outbox carries the facts | `Watchdog.Reporting.EventStore` |
| `watchdog.reporting.namespace` | `Default` | The namespace of that event store | `Watchdog.Reporting.Namespace` |
| `watchdog.reporting.operatorAudience` | empty | The operator audience of the reporting link | `Watchdog.Reporting.OperatorAudience` |

Without `watchdog.reporting` the watchdog still runs and leaves its report, and nothing is published.

## Image retention

Off unless enabled. What it removes, and why it needs the node's container runtime socket, is in [Keep the images of the nodes down](./image-retention.md#values), which also lists these values.

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `imageRetention.enabled` | `false` | Installs a DaemonSet that keeps the newest versions of the images of every Performance on each node and removes the older ones | `ImageRetention` |
| `imageRetention.keep` | `2` | How many versions to keep: the current one and the ones before it | `ImageRetention.Keep` |
| `imageRetention.interval` | `10m` | How often each node is looked at | `ImageRetention.Interval` |
| `imageRetention.dryRun` | `false` | Logs what would be removed and removes nothing | `ImageRetention.DryRun` |

## Operator

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `metrics.port` | `9090` | The port of the Prometheus metrics at `/metrics`. `0` turns them off. The five metrics are `showrunner_understudy_backups_total`, `showrunner_understudy_last_backup_timestamp_seconds`, `showrunner_understudy_last_backup_size_bytes`, `showrunner_understudy_healthy` and `showrunner_understudy_unclaimed_databases` | `Values` |
| `replicaCount` | `1` | The number of operator replicas. The chart's comment says more replicas give a standby and not throughput, but the operator's code does not turn leader election on. See [how Stage Manager works](./how-stage-manager-works.md#one-replica) | `Values` |
| `managedNamespaces` | `[]` | The namespaces the operator manages resources in. It may read and write Secrets, ConfigMaps and the workloads there, through a Role in each, and nowhere else. Empty means the release namespace. Every listed namespace must exist before the chart is installed | `ManagedNamespaces` |
| `serviceAccount.create` | `true` | Creates the service account the operator runs as | `Values` |
| `serviceAccount.name` | empty | The name of the service account. Empty uses the full name of the release | `Values` |
| `serviceAccount.annotations` | `{}` | Annotations of the service account | `Values` |
| `nameOverride`, `fullnameOverride` | empty | Override the name used for the operator's resources | `Values` |
| `extraEnv` | `[]` | Extra environment variables of the operator. Put no secret value here; use an existing Secret and `valueFrom` | `Values` |

## Secrets providers

How the operator reaches the secrets providers of the environments it resolves. The environment file says which provider an environment uses. These values only give the operator the identity to use. See [environments and secrets](./environments-and-secrets.md).

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `environments.azureKeyVault.workloadIdentity.enabled` | `false` | Uses Azure workload identity | `Values` |
| `environments.azureKeyVault.workloadIdentity.clientId` | empty | The client id of the managed identity or app registration that may read the vault. Federate it with the service account of the release | `Values` |
| `environments.azureKeyVault.workloadIdentity.tenantId` | empty | The tenant id | `Values` |
| `environments.hashiCorpVault.kubernetesRole` | empty | The role on the Vault Kubernetes auth method that the operator logs in with | `Values` |
| `environments.hashiCorpVault.authMount` | empty | The mount of the Kubernetes auth method. Empty uses `kubernetes` | `Values` |
| `environments.hashiCorpVault.namespace` | empty | The Vault namespace, for Vault Enterprise | `Values` |
| `environments.hashiCorpVault.tokenSecretName` | empty | A Secret that holds a Vault token under the key `token`, for clusters without Kubernetes auth. Prefer Kubernetes auth | `Values` |

## Pod

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `resources` | Requests 100m CPU and 128Mi memory, limit 256Mi memory | Resources of the operator pod | `Values` |
| `podSecurityContext` | Non-root, `RuntimeDefault` seccomp profile | The pod security context | `Values` |
| `securityContext` | No privilege escalation, read-only root file system, all capabilities dropped | The container security context | `Values` |
| `podAnnotations`, `podLabels` | `{}` | Annotations and labels of the pod | `Values` |
| `nodeSelector`, `tolerations`, `affinity` | `{}`, `[]`, `{}` | Where the pod may be scheduled | `Values` |
| `priorityClassName` | empty | The priority class of the pod | `Values` |
