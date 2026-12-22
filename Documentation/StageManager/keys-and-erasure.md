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
- For each event store and namespace, it reads the keys from the Vault, under `secret/<event store>/<namespace>` and `secret/k1/<event store>/<namespace>`, the layout older Chronicle versions wrote and the one Chronicle writes now.
- It encrypts the result as CMS to the customer's public certificate, and stores only the encrypted file, `Keys.cms`, with a [manifest](./backup-catalog.md) of type `Keys`. The plain text is not stored.
- The Vault token is read from `keys.vaultTokenSecret`, under the key `token` unless the Secret reference names another. For the relevant paths in the `secret` KV v2 mount, it needs `list` under `secret/metadata/` and `read` under `secret/data/`.
- For an HTTPS Vault with a private CA, [give the backup jobs the Vault CA bundle](./understudy.md#trust-a-private-ca-for-vault).

### The certificate

The certificate is the customer's public certificate in PEM form, in the Secret named by `keys.certificateSecret`, under the key `certificate.pem` unless another is named. Put only the public part in the cluster. A Secret that holds a private key makes `KeyBackupsReady` false with the reason `CertificateHasPrivateKey`. Keep the private key out of the cluster.

With `keys.certificateFromOperator: true`, you do not bring a certificate. The public certificate is published by Cratis Direct to the Chronicle the Understudy reports through, and Stage Manager keeps it in the certificate Secret, which it creates when `certificateSecret` names none. Cratis Direct then holds the private key in escrow. This needs `reporting.inboxSequence`. See [the Understudy](./understudy.md#key-backups).

## Why the keys bucket expires its objects

The keys bucket is separate from the data bucket, and has its own credentials. `keys.maxAgeDays` defaults to 35 and is capped by the Production's `backupMaxAgeDays`. The effective age is measured from the backup, not from the date a key was erased. The bucket lifecycle rule expires objects by age, and the pruner applies the age limit after each key backup. Lifecycle processing can lag. An erased key can remain in an earlier backup until that backup is deleted.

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
