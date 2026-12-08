---
title: Back up a Production with an Understudy
description: Schedule Chronicle database and key backups of a Production to object storage with an Understudy resource, and read their manifests, retention and status.
---

An `Understudy` backs up one [Production](./production.md). The operator turns it into Kubernetes CronJobs that dump the Production's databases to object storage, write a manifest beside every run, and apply retention. Each CronJob is owned by the Understudy, so deleting the Understudy removes its schedules. Backups that already exist in the bucket are never deleted by that.

## Create an Understudy

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: Understudy
metadata:
  name: chronicle
  namespace: shows
spec:
  productionRef: chronicle
  schedule: "0 * * * *"
  maxAgeDays: 35
  retention:
    hourly: 24
    daily: 7
    weekly: 4
  storage:
    provider: S3
    endpoint: https://s3.example.com
    region: eu-north-1
    bucket: chronicle-backups
    credentialsSecretName: backup-credentials
```

| Field | Meaning |
| --- | --- |
| `productionRef` | The Production in the same namespace to back up |
| `target` | Instead of `productionRef`: a Chronicle that Stage Manager does not run, named by the Secrets that hold its connection string and its MongoDB connection string, and optionally its Vault address. The Understudy reads what that Chronicle uses and creates or changes nothing of it. Backups are filed under `target.name`, which a Production of the same name later keeps |
| `schedule` | A cron expression. Defaults to hourly |
| `retention` | How many hourly, daily, weekly, monthly and yearly backups to keep. Defaults to 24 hourly, 7 daily and 4 weekly |
| `maxAgeDays` | The age after which a backup is removed whatever the tiers say. Defaults to 35 |
| `databasePrefix`, `databases` | Which databases belong to the Production. The operator discovers the Chronicle event stores, namespaces and read-model databases and reports databases it cannot attribute as unclaimed |
| `storage` | Where the backups go |
| `keys` | Optional: back up the Production's encryption keys, see below |
| `reporting` | Optional: `eventStore`, `namespace` and `operatorAudience` of the Chronicle outbox the facts of the backups (`UnderstudyBackupTaken`, `BackupFailed` and the others) are appended to. The Chronicle's own link to the operator carries them, so Stage Manager exposes nothing for the operator to call and dials nothing itself. A fact that cannot be appended stays unreported and is tried again on the next pass |
| `reporting.inboxSequence`, `reporting.transferHost` | Optional: lets the operator ask for a file of a backup. The Understudy reads `BackupDownloadRequested` from that inbox sequence of the Chronicle and sends the file with an HTTPS `PUT` to the address in the request, over a connection it opens itself. It answers only requests for its own Production that have not expired, whose address is HTTPS with no credentials on exactly `transferHost`, and whose file the manifest of that backup lists. It follows no redirect and reports `BackupDownloaded` when the receiver accepted the file |
| `reporting.routes` | Optional: for one Chronicle that holds the event stores of several products, each connected to the operator on its own. Each route names the `eventStores` it covers and the `eventStore` whose outbox carries them, with its own `inboxSequence`, `transferHost` and `operatorAudience`. A fact is reported to the route that owns the backup's event store (the second segment of its `BackupId`); what is about no event store, such as a failed job, goes to every destination. A request for a file can only fetch a backup of an event store its route owns, and each route has its own read position in the status |
| `reporting.stagedoor` | Optional: report to Cratis Direct through [Stagedoor](../Stagedoor/design.md) instead of a Chronicle. `endpoint` is the HTTPS address of Stagedoor and `enrollmentSecret` names a Secret that holds the `stage-manager` enrollment code under the key `code`. The operator redeems the code once, generates the key itself, keeps the identity in a Secret named `<understudy>-stagedoor` and renews it at half of its life. Facts are sent and the files Direct is waiting for are fetched with requests the Understudy signs with that identity, so Direct never connects in and no Chronicle is involved. A request is answered only for a file the manifest of one of the Understudy's backups lists; others are refused |
| `legacyImport` | Optional: where the archives of an earlier rolling backup script are, to be copied into the Understudy's layout once. See [Taking over from an earlier backup script](#taking-over-from-an-earlier-backup-script) |
| `image`, `workSize` | The job image and the scratch space it dumps into. The image defaults to the operator's own Understudy image |

## Object storage

The storage provider is one of `S3` (any S3-compatible endpoint, with `pathStyle` for those that need it), `AzureBlob` (`blobServiceUrl`) or `Volume` (`volumeClaimName`, for a PersistentVolumeClaim). Credentials come from a Secret named by `credentialsSecretName` and are never written into the status, events or logs.

Every provider implements the same abstraction, `IObjectStorage`: put, open for read, list by prefix, delete, create a time-limited download link, inspect the bucket and try to enforce an expiry lifecycle on it. When the provider can enforce expiry itself, the `LifecycleEnforced` condition says so; otherwise the pruner enforces it.

The principal of a bucket needs object access and, for the bucket itself, `s3:ListBucket`, `s3:GetBucketVersioning`, `s3:GetBucketObjectLockConfiguration`, `s3:GetLifecycleConfiguration` and `s3:PutLifecycleConfiguration`: the Understudy reads the bucket's rules and applies its expiry rule. The expiry request carries a `Content-MD5` header, which services such as UpCloud Managed Object Storage require.

## Share a bucket safely with prefix

Set `storage.prefix` (for example `understudy/`) whenever the bucket also holds backups that something else made. The Understudy writes, lists, prunes and expires only under the prefix, and the expiry rule on the bucket is scoped to it, so objects outside it are neither listed nor removed. Without a prefix the whole bucket belongs to the Understudy, and its pruner removes any file under the Production's folder that no manifest describes.

## Taking over from an earlier backup script

To replace a script that wrote rolling archives (`{scope}/{year}/hour-HH.tgz`, `day-ddd`, `week-WW`, `month-MM` and `{scope}/{year}.tgz`) without losing them, add `legacyImport` and a `storage.prefix`:

```yaml
spec:
  storage:
    prefix: understudy/
    # ...
  legacyImport:
    storage:
      provider: Volume
      volumeClaimName: db-backups
    supplementalGroups: [1001]
```

`supplementalGroups` adds the import Job to those groups, so it can read archives a script left readable to a group only (the rolling script of Cratis Infrastructure writes them `0640` for group 1001). The Job still runs as a non-root user with the archives mounted read-only, and the backup Jobs are never added to the group.

The operator creates one Job, `<name>-legacy-import`, that copies the archives. It only reads the old storage (a volume is mounted read-only) and never changes or deletes anything in it. For each archive it unpacks the database dumps, checks that each is a complete gzip stream, writes it, reads it back and compares the SHA-256, and only then writes the manifest of the run, which carries the Chronicle version `legacy-import`. A run whose manifest exists is skipped, so the import can be repeated. Archives that the retention policy would not keep are left alone, because the pruner would remove them on its first pass. A `vault-keys.json` inside an archive holds keys in clear text and is never copied. The imported runs are reported like any backup. Delete the Job to run the import again, and remove `legacyImport` when it has completed.

When both buckets are the same, the operator refuses the spec until `storage.prefix` is set (`LegacyBucketNeedsPrefix`).

## What a backup looks like

Each run writes its files under a layout keyed by Production, event store, namespace and time, and finishes by writing `manifest.json`. The manifest is written last and only when every file was written, so a run with a manifest is complete, and the manifests alone are enough to list every backup.

The manifest records the schema version, the Production, the event store and namespace (null at a higher level), when the run started, the Chronicle version the Production ran, the retention in force and the entries: their type, database, file and size.

## Retention

After each run the pruner keeps every backup that qualifies for a tier (hourly, daily, weekly, monthly, yearly) and removes the rest, together with anything older than `maxAgeDays`. Files without a manifest, left by an interrupted run, are counted as orphans and removed.

## Key backups

When `keys` is set, a second CronJob reads the Production's encryption keys from the Vault, encrypts them for the certificate in `certificateSecret` as CMS, and stores only the encrypted result, with its own schedule, `maxAgeDays` and `storage`. The Vault token is read from `vaultTokenSecret`. The key bucket must not be the same as the data bucket: the operator refuses a key backup that would put keys beside the data they protect (`KeyBackupsReady`).

An Understudy that reports through Stagedoor can set `keys.certificateFromStagedoor: true` instead of bringing a certificate. The operator then reads the public recovery certificate Cratis Direct holds for the environment (`GET /stagedoor/recovery-certificate`, a signed request) and keeps it in the certificate Secret, which it creates under the name `<understudy>-recovery-certificate` when `certificateSecret` names none. Only the public certificate crosses the link; Cratis Direct keeps the private key in escrow and a person who may operate the product downloads it from Direct. If Direct cannot be reached, the Secret stays as it was and the keys keep being encrypted to the certificate they were.

### One Chronicle, several products

A Chronicle that holds the event stores of products owned by different organizations is enrolled once per environment. Name each other environment as a route under `reporting.stagedoor.routes`, with the `eventStores` it owns and an `enrollmentSecret` holding its code. The backups of those event stores are reported through that route, and only that route may download their files. The environment named by `enrollmentSecret` above keeps everything else: the other event stores, the system databases and the key backups. A store belongs to one route at most, and a route's identity is kept in the Secret `<understudy>-stagedoor-<name>`.

When `reporting.stagedoor` is first set, the Understudy also reports the backups that already exist, so Cratis Direct shows the history and not only what is taken from then on. It reports the backups the retention policy keeps, newest first, a few hundred each pass, and remembers how far it got (`status.historyReportedBefore`, then `status.historyReportedTo`), so a restart or an unreachable Cratis Direct resumes where it stopped. They are the same facts a run reports, so Cratis Direct records each once.

## Status

`kubectl get understudy` shows the phase, the last backup and its size. The status carries these conditions:

| Condition | True when |
| --- | --- |
| `SpecValid` | The spec is complete and consistent |
| `ProductionFound` | The referenced Production exists |
| `StorageReady` | The bucket can be reached and written |
| `LifecycleEnforced` | Expiry is enforced by the storage itself |
| `Scheduled` | The CronJobs exist |
| `BackupsHealthy` | The latest runs succeeded and are recent enough |
| `KeyBackupsReady` | Key backups are configured safely, when `keys` is set |

The operator records Kubernetes events for the facts of a run (`UnderstudyBackupTaken`, `BackupFailed` and so on) and serves Prometheus metrics at `/metrics` on the port of `metrics.port` in the chart (`showrunner_understudy_*`). The metrics are labelled with the Production, the type of backup and the outcome, never with a tenant or a person.

## Events and contracts

The facts of backups are published as contracts in the `Cratis.Showrunner.Understudy.Contracts` package, with a `BackupId` per run, so other services can react without referencing the operator.

## Install requirements

The chart grants the operator the rights to manage CronJobs and list Jobs in the namespaces it manages. The backup job image, `cratis/showrunner-understudy-image`, contains `mongodump`; the chart's `understudy.image` value selects it.
