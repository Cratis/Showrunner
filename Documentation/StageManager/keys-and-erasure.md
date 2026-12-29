---
title: Keys, erasure and backups
description: Explains where Chronicle's encryption keys live for each Vault mode, how the Understudy key backup encrypts and stores them, why the keys bucket must expire its objects, and what is not available yet.
---

Chronicle encrypts personal data with keys. Erasing a person means erasing their key, so that the data that remains cannot be read. A backup that brings an erased key back would undo that. This page explains how the [Understudy](./understudy.md) handles that.

## Where the keys live

A [Production](./production.md#vault) says where Chronicle keeps its keys with `vault.mode`:

- **With a Vault**, the keys are in the Vault, not in the databases the data backup dumps. They are backed up separately only if the Understudy has `keys` configured.
- **With `None`**, the default, the keys are in Chronicle's database and travel inside the `Events` backup of each namespace. A restore of that backup then brings back keys that were erased. Use a Vault when erasure must survive restores.

Whichever the mode, this page is about Chronicle's encryption keys. The other Secrets of a Production that a restore needs are in [Secrets a restore needs](#secrets-a-restore-needs).

## Secrets a restore needs

A [Production](./production.md) has Kubernetes Secrets that its data depends on. **No backup holds them**, neither the data backup nor the key backup. Deleting the Production deletes the federation key, credentials, operator and keystore password Secrets. **Copy them before you delete a Production.**

When a restored database holds data and one of these Secrets is gone, Stage Manager generates a new value that does not match the data. With an empty database, new values are fine.

| Secret | What you lose without it | Permanent loss of data |
| --- | --- | --- |
| `<name>-chronicle-federation-key` | Chronicle cannot read the private key of its federation identity. A linked Production must enroll again. If this Production hosts the authority, the authority key is unreadable and everyone enrolled with it is affected | **Yes** |
| `<name>-chronicle-encryption` | The [data it protects](./production.md#chronicle-encryption-certificate), such as webhook credentials and signing keys | **Yes** |
| `<name>-chronicle-credentials` | Applications cannot sign in, and nobody holds the generated administrator password | No |
| `<name>-chronicle-operator` | Stage Manager cannot sign in to Chronicle, and `OperatorClientReady` is false | No |

A restore needs these four. With Chronicle earlier than 16.34.0 there is no `<name>-chronicle-encryption`. A restore then needs `<name>-chronicle-tls` and `<name>-chronicle-keystore` instead, five in all. Without them, the data they protect is permanently lost.

The Understudy of a Production reports the condition [`ProductionSecretsIncluded`](./understudy.md#status) as `False` with the reason `NotIncluded`, and names the Secrets. It stays `False`, also after you have made a copy. It is information, not a failed backup, and it does not change the phase of the Understudy. If you alert on every false condition, exclude this one. An Understudy with a `target` does not have it.

### Make an encrypted copy

The commands use a Production named `ledger` in the namespace `apps`. `certificate.pem` is a public certificate in PEM form. Keep its private key outside the cluster: whoever holds it can read the copy, sign in to Chronicle with what is in it and use the federation identity.

```bash
set -o pipefail
copy="ledger-secrets-$(date -u +%Y%m%dT%H%M%SZ).cms"
kubectl get secret -n apps -o json \
  ledger-chronicle-federation-key ledger-chronicle-credentials \
  ledger-chronicle-operator ledger-chronicle-encryption \
  | jq '.items[].metadata |= with_entries(select(.key | IN("name", "namespace", "labels", "annotations")))' \
  | openssl cms -encrypt -binary -aes-256-cbc -outform DER \
      -recip certificate.pem -out "$copy"
```

With Chronicle earlier than 16.34.0, name `ledger-chronicle-tls ledger-chronicle-keystore` instead of `ledger-chronicle-encryption`.

Keep the copy only if the command succeeds. When a Secret is missing, the command fails but can still write a file. The values pass only through the pipe, so they are never written unencrypted.

The `jq` step keeps the name, namespace, labels and annotations of each Secret and removes the rest of its metadata. **The owner references must be removed**, because Kubernetes can delete a restored Secret whose owner no longer exists.

Test that you can decrypt the copy, on the machine that holds the private key, here `private-key.pem`. This prints the names of the Secrets and of their entries, and no values:

```bash
set -o pipefail
openssl cms -decrypt -binary -inform DER -in "$copy" -inkey private-key.pem -recip certificate.pem \
  | jq -r '.items[] | .metadata.name + ": " + (.data | keys | join(", "))'
```

Check that every Secret you named is listed. Then store the copy apart from the data backups.

Copy again after the first start of the Production, and after you change one of these Secrets by hand, for instance when you [replace the encryption certificate](./production.md#replace-the-encryption-certificate-before-it-expires). A copy made before an [upgrade](./production.md#before-upgrading-an-existing-production) that created `<name>-chronicle-encryption` does not hold that Secret. With Chronicle earlier than 16.34.0, also copy again after the TLS certificate is renewed.

The copy does not hold the keys of erased people, so it does not need the expiry of the key backups.

### Put the Secrets back

1. Create the namespace.
2. Put the Secrets back **before you create the Production**. `copy` is the file you made:

   ```bash
   set -o pipefail
   openssl cms -decrypt -binary -inform DER -in "$copy" -inkey private-key.pem -recip certificate.pem \
     | kubectl create -f -
   ```

   `kubectl create` never replaces a Secret that exists. If it reports `AlreadyExists`, see [When new values have been generated](#when-new-values-have-been-generated).

3. Restore the database and create the Production. Restore an `External` database first. A `Managed` database exists only after you create the Production, so create it, restore the database, and then restart Chronicle with `kubectl rollout restart statefulset/ledger-chronicle -n apps`.

A Secret you put back before the Production exists has no owner reference, so it remains when the Production is deleted. Remove it yourself when its data is no longer needed.

### When new values have been generated

If the Production was created before the Secrets were put back, Stage Manager has generated new values and Chronicle may have written data with them. **Do not overwrite the new Secrets with the old ones.** That makes whatever was written with the new values unreadable. First [make an encrypted copy](#make-an-encrypted-copy) of the new Secrets, then handle each one.

Leave a Secret as it is when it already holds the same values as the old copy, for instance because an earlier attempt was interrupted or the Secret remained when the Production was deleted.

| Secret | What to do |
| --- | --- |
| `<name>-chronicle-encryption` | Keep the new active pair. Add every pair from the old Secret, the active one included, as the next contiguous `previous-<n>.p12` and `previous-<n>.password` entries. Skip a certificate that is already there: Chronicle does not start when the same certificate is listed twice |
| `<name>-chronicle-tls` and `<name>-chronicle-keystore`, from Chronicle earlier than 16.34.0 | With Chronicle 16.34.0 or later, add the old `keystore.p12` and its password to `<name>-chronicle-encryption` as the next previous pair, unless its certificate is already there. An earlier version reads only one keystore, so upgrade it before you restore |
| `<name>-chronicle-federation-key` | It holds one key, so only the data of one side stays readable. Put the old key back to keep the restored federation identity. A federation identity made with the new key must then enroll again |
| `<name>-chronicle-credentials` and `<name>-chronicle-operator` | Put the old ones back. No stored data depends on them |

Once Stage Manager has reconciled the change, restart Chronicle with `kubectl rollout restart statefulset/ledger-chronicle -n apps`.

### The certificate authority

`<name>-ca` is not needed to read any stored data. It holds the private key of the authority that signs Chronicle's TLS certificate. Without it, cert-manager makes a new authority, and applications that hold their own copy of the old `ca.crt` stop trusting Chronicle once its TLS certificate is issued again. The connection Secret follows the new authority by itself.

Keeping a copy is recommended. Whoever can decrypt it can issue certificates that those applications trust.

```bash
set -o pipefail
ca_copy="ledger-ca-$(date -u +%Y%m%dT%H%M%SZ).cms"
kubectl get secret -n apps -o json ledger-ca \
  | jq '.metadata |= with_entries(select(.key | IN("name", "namespace", "labels", "annotations")))' \
  | openssl cms -encrypt -binary -aes-256-cbc -outform DER \
      -recip certificate.pem -out "$ca_copy"
```

Put it back before you create the Production:

```bash
set -o pipefail
openssl cms -decrypt -binary -inform DER -in "$ca_copy" -inkey private-key.pem -recip certificate.pem \
  | kubectl apply -f -
```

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
