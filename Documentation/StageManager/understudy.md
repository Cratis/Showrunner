---
title: Back up a Production with an Understudy
description: Schedule Chronicle database and key backups of a Production to object storage with an Understudy resource, and read their manifests, retention and status.
---

An `Understudy` backs up one [Production](./production.md). The operator turns it into Kubernetes CronJobs that dump the Production's databases to object storage, write a manifest beside every run, and apply retention. Each CronJob is owned by the Understudy, so deleting the Understudy removes its schedules. Backups that already exist in the bucket are never deleted by that.

## Create an Understudy

This example backs up the `ledger` Production in the `apps` namespace from [the Production example](./production.md#a-production-on-an-external-mongodb). Create the S3 bucket and the `backup-credentials` Secret first. See [what the bucket needs](./object-storage.md#what-the-bucket-needs) for permissions.

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: Understudy
metadata:
  name: ledger-backup
  namespace: apps
spec:
  productionRef: ledger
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
| `schedule` | A cron expression. Defaults to hourly (`0 * * * *`) |
| `retention` | How many hourly, daily, weekly, monthly and yearly backups to keep. Defaults to 24 hourly, 7 daily and 4 weekly; monthly and yearly are off. See [retention](#retention) |
| `maxAgeDays` | The age after which a backup is removed whatever the tiers say. Defaults to 35, capped by the Production's `backupMaxAgeDays` |
| `databasePrefix`, `databases` | Which databases belong to the Production, and what the names look like: see [what gets backed up](./what-gets-backed-up.md). The operator discovers the Chronicle event stores, namespaces and read-model databases and reports databases it cannot attribute as unclaimed |
| `storage` | Where the backups go |
| `keys` | Optional: back up the Production's encryption keys, see [key backups](#key-backups). By default they run daily at 02:00 and the configured expiry age is 35 days |
| `reporting` | Optional: `eventStore`, `namespace` and `operatorAudience` of the Chronicle outbox the facts of the backups (`UnderstudyBackupTaken`, `BackupFailed` and the others) are appended to. The Chronicle's own link to the operator carries them, so Stage Manager exposes nothing for the operator to call and dials nothing itself. A fact that cannot be appended stays unreported and is tried again on the next pass |
| `reporting.inboxSequence`, `reporting.transferHost` | Optional: lets the operator ask for a file of a backup. It reads `BackupDownloadRequested` from that inbox sequence through its own client of the Production, or with the `target` Secret for a Chronicle it does not run, and sends the file with an HTTPS `PUT` to the address in the request, over a connection it opens itself. It answers only requests for its own Production that have not expired, whose address is HTTPS with no credentials on exactly `transferHost`, and whose file the manifest of that backup lists. It follows no redirect and reports `BackupDownloaded` when the receiver accepted the file |
| `reporting.routes` | Optional: for one Chronicle that holds the event stores of several products, each connected to the operator on its own. Each route names the `eventStores` it covers and the `eventStore` whose outbox carries them, with its own `inboxSequence`, `transferHost` and `operatorAudience`. A fact is reported to the route that owns the backup's event store (the second segment of its `BackupId`); what is about no event store, such as a failed job, goes to every destination. A request for a file can only fetch a backup of an event store its route owns, and each route has its own read position in the status |
| `legacyImport` | Optional: where the archives of an earlier rolling backup script are, to be copied into the Understudy's layout once. See [Taking over from an earlier backup script](#taking-over-from-an-earlier-backup-script) |
| `image`, `workSize` | The job image and the scratch space it dumps into. The image defaults to the operator's own Understudy image. `workSize` defaults to `10Gi` and must hold the largest database |
| `suspend` | Pauses the scheduled backups when `true`. Defaults to `false` |

## Object storage

The storage provider is one of `S3` (any S3-compatible endpoint), `AzureBlob` or `Volume`, and credentials come from a Secret named by `credentialsSecretName`; they are never written into the status, events or logs. [Set up object storage for backups](./object-storage.md) shows each provider, the Secret, the permissions a bucket needs and what `LifecycleEnforced` means.

## Share a bucket safely with prefix

Set `storage.prefix` (for example `understudy/`) to separate these backups from objects written by another tool. Multiple Understudies need separate S3 buckets if they rely on lifecycle expiry, even with different prefixes. See [sharing a bucket](./object-storage.md#share-a-bucket).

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

Each run writes its files under a layout keyed by Production, event store, namespace and time, and finishes by writing `manifest.json`. [The backup catalog](./backup-catalog.md) is the reference for the layout and the manifest. The manifest is written last and only when every file was written, so a run with a manifest is complete, and the manifests alone are enough to list every backup.

The manifest records the schema version, the Production, the event store and namespace (null at a higher level), when the run started, the configured Chronicle version, the data-backup retention settings and the entries: their type, database, file, size (`sizeBytes`) and SHA-256 (`sha256`). The retention settings in a manifest do not show when a key backup expires.

## Retention

After each run the pruner (see [the backup catalog](./backup-catalog.md#retention)) keeps every backup that qualifies for a tier (hourly, daily, weekly, monthly, yearly) and removes the rest, together with anything older than `maxAgeDays`, capped by the Production's `backupMaxAgeDays`. Files without a manifest, left by an interrupted run, are counted as orphans and removed.

## Key backups

When `keys` is set, a second CronJob backs up Chronicle's `secret` KV v2 mount. It writes one backup per discovered namespace and, when anything is left, one `Keys` backup for the Production. That backup has no event store or namespace and uses `_/_` with `-keys` after the timestamp, so it does not overwrite a Vault snapshot taken at the same time. A run fails if the mount cannot be fully read or has no keys. Chronicle's layout and migration markers are backed up but do not count as keys. A run that finds no keys skips empty namespace backups. Pruning starts only after every key backup in the run succeeds.

The job encrypts each backup for the public certificate in `certificateSecret` as CMS. It has its own schedule (daily at 02:00 by default), `maxAgeDays` (35 by default, capped by the Production's `backupMaxAgeDays`) and `storage`. The token from `vaultTokenSecret` needs `list` on `secret/metadata/` and `secret/metadata/*` and `read` on `secret/data/*`. See [Keys, erasure and backups](./keys-and-erasure.md) for details.

The key backups do not hold the Kubernetes Secrets of the Production. Keep your own encrypted copy of the [Secrets a restore needs](./keys-and-erasure.md#secrets-a-restore-needs).

The key bucket must not be the same as the data bucket: the operator refuses a spec that would put keys beside the data they protect (`KeysBucketShared`), and refuses key backups to a bucket that cannot prove it expires keys (`KeyBackupsReady`).

An Understudy that reports to the operator through a Chronicle can set `keys.certificateFromOperator: true` instead of bringing a certificate. The operator publishes the public recovery certificate it holds for the environment as a `RecoveryCertificatePublished` fact to the inbox of that Chronicle, and the Stage Manager keeps the newest one in the certificate Secret, which it creates under the name `<understudy>-recovery-certificate` when `certificateSecret` names none. Only the public certificate crosses the link; the operator keeps the private key in escrow. If no certificate has arrived or the Chronicle cannot be reached, the Secret stays as it was and the keys keep being encrypted to the certificate they were.

### Trust a private CA for Vault

When Vault uses HTTPS with a private CA, set `keys.vaultCaBundle` to give the keys CronJob and Vault snapshot Job additional trusted CA certificates. System trust still applies, and the Vault certificate must always match the hostname. The bundle must include the self-signed root; it can also include intermediates and comments, but no private keys.

Add this to the Understudy's existing `spec.keys` settings:

```yaml
spec:
  keys:
    vaultCaBundle:
      configMapName: vault-ca
      key: ca.crt
```

Use `secretName` instead of `configMapName` to read the bundle from a Secret. Name exactly one source in the Understudy's namespace. The key defaults to `ca.crt`. For a ConfigMap, put the PEM text in `data`, not `binaryData`.

The operator reports `VaultCaBundleNotFound` on `KeyBackupsReady` when the source or key is missing and `VaultCaBundleInvalid` when the PEM is malformed or lacks a root. For an HTTP Vault, the operator still checks the bundle, but no TLS takes place.

To rotate the CA, put the old and new CA certificates in the bundle, switch Vault to the new certificate, then remove the old CA. Each new job reads the current bundle.

### Take a snapshot of the whole Vault

Set `keys`, then annotate the Understudy to take one snapshot of the whole Vault:

```shell
kubectl annotate understudy <name> showrunner.cratis.io/vault-snapshot="$(date -u +%Y-%m-%dT%H:%M:%SZ)" --overwrite
```

Any value works. Changing the value starts one Job. Leaving it as it is starts nothing more. The snapshot is encrypted for the same certificate as the key backups and stored in the keys bucket as `VaultSnapshot.cms`. It contains everything in the Vault, not only the keys of one namespace.

A snapshot needs a Vault with Raft storage, and a token in `vaultTokenSecret` with `read` on `sys/storage/raft/snapshot`. A Managed Vault in the `Development` tier uses file storage, so the request is refused with `VaultSnapshotAccepted` false and the reason `FileStorage`. The key backups of that Vault still run.

### One Chronicle, several products

A Chronicle that holds the event stores of products owned by different organizations is connected to each product on its own. Name each other product as a route under `reporting.routes`, with the `eventStores` it owns and the `inboxSequence` its requests arrive in. The backups of those event stores are reported to that route, and only that route may download their files. The destination named by `reporting.eventStore` keeps everything else: the other event stores, the system databases and the key backups.

## Status

`kubectl get understudy` shows the phase, the last backup and its size. The status carries these conditions:

| Condition | True when |
| --- | --- |
| `SpecValid` | The spec is complete and consistent |
| `ProductionFound` | The referenced Production exists |
| `ProductionSecretsIncluded` | The backups hold the Secrets of the Production that a restore needs. No backup holds them yet, so it is `False` with the reason `NotIncluded`; see [Secrets a restore needs](./keys-and-erasure.md#secrets-a-restore-needs). Not present with a `target` |
| `StorageReady` | The bucket can be reached and written |
| `LifecycleEnforced` | Expiry is enforced by the storage itself |
| `Scheduled` | The CronJobs exist |
| `BackupsHealthy` | The latest runs succeeded and are recent enough |
| `KeyBackupsReady` | Key backups are configured safely, when `keys` is set |
| `VaultSnapshotAccepted` | A job was started for the requested Vault snapshot. Present only while the snapshot annotation is set and key backups are ready. It does not say that the snapshot succeeded |

The operator records Kubernetes events for the facts of a run (`UnderstudyBackupTaken`, `BackupFailed` and so on) and serves Prometheus metrics at `/metrics` on the port of `metrics.port` in the chart (`showrunner_understudy_*`). The metrics are labelled with the Production, the type of backup and the outcome, never with a tenant or a person.

## Events and contracts

The facts of backups are published as contracts in the `Cratis.Showrunner.Understudy.Contracts` package, with a `BackupId` per run, so other services can react without referencing the operator.

## Install requirements

The chart grants the operator the rights to manage CronJobs and list Jobs in the namespaces it manages. The backup job image, `cratis/showrunner-understudy-image`, contains `mongodump`; the chart's `understudy.image` value selects it.
