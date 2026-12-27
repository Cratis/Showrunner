---
title: Keys, erasure and backups
description: Explains where Chronicle's encryption keys live for each Vault mode, how the Understudy key backup encrypts and stores them, why the keys bucket must expire its objects, and what is not available yet.
---

Chronicle encrypts personal data with keys. Erasing a person means erasing their key, so that the data that remains cannot be read. A backup that brings an erased key back would undo that. This page explains how the [Understudy](./understudy.md) handles that.

## Where the keys live

A [Production](./production.md#vault) says where Chronicle keeps its keys with `vault.mode`:

- **With a Vault**, the keys are in the Vault, not in the databases the data backup dumps. They are backed up separately only if the Understudy has `keys` configured.
- **With `None`**, the default, the keys are in Chronicle's database and travel inside the `Events` backup of each namespace. A restore of that backup then brings back keys that were erased. Use a Vault when erasure must survive restores.

Whichever the mode, this page is about Chronicle's encryption keys. It does not describe the other Secrets a Production creates.

## The key backup

Set `keys` on an Understudy of a Production with a Vault, and a second CronJob backs the keys up. Without a Vault, the key backup takes nothing, and `KeyBackupsReady` is false with the reason `NoVault`.

- It runs on its own schedule, daily at 02:00 by default.
- For each event store and namespace it can discover, it reads both the older paths and the current `k1/` paths in Chronicle's `secret` KV v2 mount. It writes a namespace backup even if that namespace has no keys, as long as the run found keys somewhere in the mount.
- It puts any remaining secrets in one backup for the Production. This includes Chronicle's internal secrets, the layout marker, and secrets for event stores the backup client cannot discover. Chronicle uses this entire mount. A run fails if it cannot read the full mount or finds no keys. Chronicle's layout marker and migration lock are backed up, but neither counts as a key. If no keys are found, the run does not write empty namespace backups or prune previous backups. Namespace backups already written are kept.
- It only reads the latest version of a secret. Deleted secrets are not included in new backups.
- It encrypts the result as CMS to the customer's public certificate, and stores only the encrypted file, `Keys.cms`, with a [manifest](./backup-catalog.md) of type `Keys`. The plain text is not stored.
- The Vault token is read from `keys.vaultTokenSecret`, under the key `token` unless the Secret reference names another. It needs `list` on the mount root (`secret/metadata/`) and on all paths beneath it (`secret/metadata/*`), plus `read` on `secret/data/*`. A token limited to known event stores or namespaces is not enough.
- For an HTTPS Vault with a private CA, [give the backup jobs the Vault CA bundle](./understudy.md#trust-a-private-ca-for-vault).

### Update an existing Vault policy

For an existing managed Vault set up with the older policy, the bootstrap does not rewrite the policy once the Chronicle token Secret exists. An authorized Vault administrator can use `vault policy read chronicle` to read the current policy into a local HCL file, add the `list` and `read` grants above while preserving the existing capabilities, and apply it in place with `vault policy write chronicle <policy-file>`. Tokens that already use the `chronicle` policy pick up the updated rules; do not delete the token Secret. If `keys.vaultTokenSecret` holds a separate token, update the policy for that token too.

For an external Vault, grant these same permissions to the backup token before enabling or upgrading key backups.

If Vault returns HTTP 401 or 403 during a key backup, the job log reports that Vault refused the backup token. On clusters that apply the Job's pod failure policy, the Understudy sets `BackupsHealthy` to `False` with reason `VaultAccessDenied`, and the `BackupFailed` event gives the same guidance. Check that the token is valid and has not expired, and that its policy allows `list` on `secret/metadata/` and `secret/metadata/*`, and `read` on `secret/data/*`. Update the policy as described above. If the cluster ignores the Job's pod failure policy, the status and event report a generic failure; check the job log for details. Vault snapshots use a different permission.

### The certificate

The certificate is the customer's public certificate in PEM form, in the Secret named by `keys.certificateSecret`, under the key `certificate.pem` unless another is named. Put only the public part in the cluster. A Secret that holds a private key makes `KeyBackupsReady` false with the reason `CertificateHasPrivateKey`. Keep the private key out of the cluster.

With `keys.certificateFromOperator: true`, you do not bring a certificate. The public certificate is published by Cratis Direct to the Chronicle the Understudy reports through, and Stage Manager keeps it in the certificate Secret, which it creates when `certificateSecret` names none. Cratis Direct then holds the private key in escrow. This needs `reporting.inboxSequence`. See [the Understudy](./understudy.md#key-backups).

## Why the keys bucket expires its objects

The keys bucket is separate from the data bucket, and has its own credentials. `keys.maxAgeDays` defaults to 35 and is capped by the Production's `backupMaxAgeDays`. The effective age is measured from the backup, not from the date a key was erased. The bucket lifecycle rule expires objects by age. The pruner also applies the age limit, but it starts only after every key backup in the run succeeds. When a key backup fails, previous backups are not pruned and orphaned objects are not removed, but the bucket still expires them. If backups keep failing for longer than the effective `maxAgeDays`, no complete key backup may be left. Act on `BackupsHealthy = False` before that happens. Lifecycle processing can lag. An erased key can remain in an earlier backup until that backup is deleted.

The job refuses a bucket that cannot prove it supports expiry before it backs up any keys:

| Reason | What it means |
| --- | --- |
| `Versioned` | The bucket has versioning on or suspended, which would keep a key after it was deleted |
| `ObjectLocked` | The bucket has object lock on, which would stop keys from being deleted |
| `NotProvable` | The provider cannot show that versioning and object lock are off, or cannot apply an expiry rule. This is the case for `AzureBlob` and `Volume` |
| `ExpiryMissing` | The expiry rule was applied but is not what the bucket reports when it is read back |

The reason is the reason of the `KeyBackupsReady` condition, and the job refuses to run with it. The data bucket and the keys bucket must not be the same bucket. A spec that names the same provider, endpoint, bucket and volume claim for both is refused as invalid, with the reason `KeysBucketShared`. See [object storage](./object-storage.md#lifecycleenforced).

## What is not available yet

Restoring keys is not available yet.
