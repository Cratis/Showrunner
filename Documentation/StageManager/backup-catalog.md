---
title: The backup catalog
description: Reference for where an Understudy files its backups in object storage, the manifest.json it writes beside every run, the backup types and how retention and the maximum age remove old runs.
---

The backup catalog is not a database or a resource. It is the files an [Understudy](./understudy.md) writes to its bucket, and the `manifest.json` beside every run that lets the operator list them. This page is the reference for that layout. For what the files contain, see [what gets backed up](./what-gets-backed-up.md).

## Layout

Every run has its own folder:

```text
<production>/<eventStore>/<namespace>/<takenAt>/
```

- A level a run does not belong to is written as `_`. A run of one event store has `_` for the namespace. A run that belongs to the Production as a whole has `_` for both.
- `<takenAt>` is the UTC time the run started, as `yyyyMMddTHHmmssZ` (for example `20250114T020000Z`), so the folders sort by time.
- A Production-wide `Keys` backup uses `<production>/_/_/<takenAt>-keys/`. Its `-keys` suffix keeps it separate from a `VaultSnapshot` taken in the same second.
- With `storage.prefix` set, all of this is below the prefix. See [object storage](./object-storage.md#share-a-bucket).
- Backups are filed under the Production's name, or under `target.name` for an Understudy that names a `target`.

Beside the run folders, the data backup writes `<production>/plan.json`, the report of the databases it found. It is described in [what gets backed up](./what-gets-backed-up.md#databases-no-rule-claims).

## The manifest

The manifest is written last and only when every file of the run was written, so a run with a manifest is complete. The manifests alone are enough to list every backup. A scope that fails leaves nothing behind: the files it wrote are removed and no manifest is written.

The file is JSON with camelCase names, and these fields:

| Field | Meaning |
| --- | --- |
| `schemaVersion` | The version of the manifest format. It is `1` today |
| `production` | The name of the Production |
| `eventStore` | The event store the run belongs to, or `null` for a run of the whole Production |
| `namespace` | The namespace the run belongs to, or `null` for a run of an event store or of the whole Production |
| `takenAt` | When the run started |
| `chronicleVersion` | The Chronicle version from the backup configuration, not a measurement of the running instance. Imported archives use `legacy-import` |
| `retention` | The data-backup tiers and effective maximum age: `hourly`, `daily`, `weekly`, `monthly`, `yearly` and `maxAgeDays`. Key manifests also record those data-backup settings; key pruning uses `keys.maxAgeDays`, capped by the Production's `backupMaxAgeDays` |
| `entries` | The files of the run |

Each entry in `entries` has these fields:

| Field | Meaning |
| --- | --- |
| `type` | What the file holds, one of the [backup types](#backup-types) |
| `database` | The database it holds, or `null` for a file that holds no database, such as encrypted keys |
| `file` | The name of the file, beside the manifest |
| `sizeBytes` | The size of the file |
| `sha256` | The SHA-256 of the file as lowercase hexadecimal, to check a download |

An example of the shape. The values are made up:

```json
{
  "schemaVersion": 1,
  "production": "chronicle",
  "eventStore": "Shop",
  "namespace": "Default",
  "takenAt": "2025-01-14T02:00:00+00:00",
  "chronicleVersion": "1.2.3",
  "retention": {
    "hourly": 24,
    "daily": 7,
    "weekly": 4,
    "monthly": 0,
    "yearly": 0,
    "maxAgeDays": 35
  },
  "entries": [
    {
      "type": "Events",
      "database": "Shop+es+Default",
      "file": "Events.archive.gz",
      "sizeBytes": 1048576,
      "sha256": "0000000000000000000000000000000000000000000000000000000000000000"
    }
  ]
}
```

## Backup types

`type` is written as its name:

| Type | What the file holds |
| --- | --- |
| `Events` | The events database of one namespace. When the Production has no Vault, the keys travel inside it |
| `ReadModels` | The read models database of one namespace |
| `EventStore` | The database of one event store |
| `Cluster` | The cluster database of the Production, `chronicle+main` |
| `Database` | A database you declared in `databases` |
| `Keys` | The encrypted secrets of one namespace or, for a Production-wide run, the encrypted secrets in Chronicle's Vault mount that the namespace backups did not cover. See [key backups](./keys-and-erasure.md) |
| `VaultSnapshot` | A snapshot of the whole Vault, encrypted to the customer's certificate. It is taken on demand |
| `Snapshot` | Exists as a type, and no job on main writes it |

## Retention

The pruner decides which runs to keep separately for each scope. A namespace, an event store, and the whole Production each have their own scope. For example, backups of the `Default` namespace in event store `Shop` do not compete with backups of another namespace or with backups of the event store itself. In the keys bucket, Production-wide key backups and Vault snapshots are evaluated separately even though both have no event store or namespace. Pruning starts only after every key backup in the run succeeds.

A run is kept when it is the latest run of one of the most recent hours, days, weeks, months or years **that have a backup**, as many of each as the tier says, and it is younger than the maximum age. Nothing older than the Understudy's `maxAgeDays`, capped by the Production's `backupMaxAgeDays`, is kept, whatever the tiers say.

| Tier | Default | Counts |
| --- | --- | --- |
| `hourly` | 24 | Hours (UTC) |
| `daily` | 7 | Days (UTC) |
| `weekly` | 4 | Weeks, which start on Monday (UTC) |
| `monthly` | 0 (off) | Months (UTC) |
| `yearly` | 0 (off) | Years (UTC) |
| `maxAgeDays` | 35 | The longest a backup is kept, in days, capped by the Production's `backupMaxAgeDays` |

Because only hours with a backup count, a gap in the backups does not shorten what the tiers keep. A tier set to `0` keeps nothing for that tier.

A run that is not kept is removed: its manifest first, then every file in its folder.

The effective maximum age is also applied as an expiry rule on the bucket, when the provider can take one, so that the bucket removes old objects even when no backup job runs. The `LifecycleEnforced` condition on the Understudy says whether the bucket reports that rule back. Where it does not, retention depends on the backup job running. See [object storage](./object-storage.md#lifecycleenforced).

### Orphans

Files in a run folder that no manifest describes are left by an interrupted run. The pruner removes them once they are older than one day, so a run that is still writing is not touched. Without a `storage.prefix`, this covers every run folder under the Production's name, which is why a shared bucket needs a prefix.
