---
title: Set up object storage for backups
description: Choose and configure the S3, Azure Blob or Volume storage of an Understudy, create its credentials Secret, confine it with a prefix and read what the LifecycleEnforced condition says.
---

An [Understudy](./understudy.md) writes its backups to object storage that you provide. This page shows how to configure each provider. The layout of what it writes is in [the backup catalog](./backup-catalog.md).

## Choose a provider

`storage.provider` is one of:

| Provider | Use it for |
| --- | --- |
| `S3` (the default) | Any S3-compatible service: UpCloud, AWS, Google Cloud Storage in S3 mode, MinIO, Cloudflare R2 and others |
| `AzureBlob` | Azure Blob Storage |
| `Volume` | A PersistentVolumeClaim. For development only |

The Secret that holds the credentials is named by `credentialsSecretName`. Credentials are never part of the spec, and they are not written into the status, events or logs.

### S3

```yaml
storage:
  provider: S3
  endpoint: https://s3.example.com
  region: eu-north-1
  bucket: chronicle-backups
  pathStyle: false
  credentialsSecretName: backup-credentials
```

- `endpoint` is the service endpoint. Empty means AWS.
- `region` is the region.
- `pathStyle: true` addresses the bucket in the path instead of the host name. MinIO and most self-hosted providers need it.

The Secret holds the keys `accessKey` and `secretKey`.

### AzureBlob

```yaml
storage:
  provider: AzureBlob
  bucket: chronicle-backups
  blobServiceUrl: https://account.blob.core.windows.net
  credentialsSecretName: backup-credentials
```

- `bucket` is the name of the container.
- `blobServiceUrl` is the service URL, such as an Azurite endpoint. Empty means the public cloud endpoint of the account.

The Secret holds the keys `accountName` and `accountKey`.

### Volume

```yaml
storage:
  provider: Volume
  volumeClaimName: db-backups
```

`volumeClaimName` is the name of a PersistentVolumeClaim that exists. The backup jobs mount it, and the files are written into it. `Volume` is for development only, and it uses no credentials Secret. The operator does not mount the volume, so it cannot read the catalog from it, and the status then does not show it.

## Create the credentials Secret

Create the Secret in the namespace of the Understudy. These are placeholders. Use your own values, and keep them out of files that are committed:

```shell
kubectl create secret generic backup-credentials \
  --namespace apps \
  --from-literal=accessKey="$ACCESS_KEY" \
  --from-literal=secretKey="$SECRET_KEY"
```

For Azure Blob, use the keys `accountName` and `accountKey` instead.

## Share a bucket

Set `storage.prefix` (for example `understudy/`) to keep an Understudy's objects apart from backups written by another tool. The Understudy writes, lists and prunes under that prefix, and scopes its expiry rule to it. Do not rely on distinct prefixes for lifecycle expiry across multiple Understudies in one S3 bucket: each writes the same rule ID and replaces the previous rule. Use a separate S3 bucket for each Understudy that relies on expiry. Without a prefix, the pruner considers files under the Production's folder even if another tool wrote them. See [the backup catalog](./backup-catalog.md#orphans).

## What the bucket needs

Create the S3 bucket before applying the Understudy. Its credentials need `s3:ListBucket` on the bucket and `s3:GetObject`, `s3:PutObject` and `s3:DeleteObject` on the backup objects. They also need `s3:GetBucketVersioning`, `s3:GetBucketObjectLockConfiguration`, `s3:GetLifecycleConfiguration` and `s3:PutLifecycleConfiguration` on the bucket. The Understudy reads the rules of the bucket and applies its expiry rule. The expiry request carries a `Content-MD5` header, which services such as UpCloud Managed Object Storage require.

## LifecycleEnforced

Besides pruning, the Understudy puts an expiry rule on the bucket for `maxAgeDays`, capped by the Production's `backupMaxAgeDays`, so that old objects go even when no backup job runs. The `LifecycleEnforced` condition of the Understudy is true when the bucket reports back an expiry rule of exactly that many days.

| Provider | What happens |
| --- | --- |
| `S3` | The operator applies the rule and reads it back. A service that has no bucket lifecycle rules gives `LifecycleEnforced` false, and the bucket is still reported as reachable |
| `AzureBlob` | The Understudy cannot apply or read an expiry rule. `LifecycleEnforced` is false |
| `Volume` | A volume has no expiry rule. `LifecycleEnforced` is false |

When it is false, retention depends on the backup job running: the pruner still removes what is past the effective maximum age after each run. See [retention](./backup-catalog.md#retention).

The bucket of the key backups is held to a stricter rule. It is refused unless the provider can show that versioning and object lock are off and can apply and read back an expiry rule. Of the three providers, only `S3` can, so key backups need an S3-compatible bucket. See [keys and erasure](./keys-and-erasure.md).
