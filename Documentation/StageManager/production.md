---
title: Run Chronicle with a Production
description: "Run Chronicle in a cluster with a Stage Manager Production: TLS, external or managed MongoDB, SQL storage, an optional Neo4j graph and sinks."
---

A `Production` is Chronicle for one or more applications. Stage Manager turns it into a running Chronicle: a StatefulSet behind a headless Service, its TLS certificate, its database, an optional Neo4j graph, and a connection Secret that applications use and nothing else. Each application on it keeps its own event stores.

## Before you start

A Production needs these in the cluster, besides [the operator](./install.md):

- **cert-manager**, which issues Chronicle's TLS certificate. Without it the Production is `Blocked` with the condition `CertManagerInstalled` false.
- **The Percona Operator for MongoDB**, only for `database.mode: Managed`. Without it a managed Production is `Blocked` with `DatabaseReady` false and the reason `PerconaOperatorNotInstalled`.
- The Secrets the spec names, in the namespace of the Production.

Create the Production in a namespace listed in the chart's `managedNamespaces`, and the Performances that use it in the same namespace: a Performance mounts the connection Secret from its own namespace.

## A Production on an external MongoDB

```yaml
apiVersion: v1
kind: Secret
metadata:
  name: ledger-mongo
  namespace: apps
stringData:
  connectionString: mongodb://chronicle:<password>@mongo.example.internal:27017/?replicaSet=rs0
---
apiVersion: showrunner.cratis.io/v1alpha1
kind: Production
metadata:
  name: ledger
  namespace: apps
spec:
  version: 19.148.0          # the tag of the cratis/chronicle production image
  replicas: 1
  database:
    kind: MongoDB
    mode: External
    connectionSecretName: ledger-mongo
```

Use a production tag of the `cratis/chronicle` image for `version`. Stage Manager refuses a tag ending in `-development` (ignoring case) for a new Production or when it changes the version. If the Production already uses the requested tag, reconciliation continues with a warning. When `status.version` is empty, Stage Manager reads the tag from the Chronicle container in the existing StatefulSet. If the StatefulSet exists but its tag cannot be read, reconciliation continues with a warning. An applied version change rolls the StatefulSet one replica at a time.

## What Stage Manager creates

Resources are named after the Production. Deleting the Production removes the resources it owns. It keeps `<name>-chronicle-encryption`, the volumes of a managed database, graph or Vault, and the Secrets `<name>-vault-keys` and `<name>-vault-chronicle` of a managed Vault.

| Resource | Name | What it is |
| --- | --- | --- |
| StatefulSet | `<name>-chronicle` | Chronicle, `replicas` of it, from `cratis/chronicle:<version>` |
| Service | `<name>-chronicle` | Headless. Its port `35000` is named `chronicle`, so DNS answers `_chronicle._tcp.<name>-chronicle.<namespace>.svc.cluster.local` and `chronicle+srv://` finds every ready replica |
| Issuer, Certificate | `<name>-selfsigned`, `<name>-ca` | A self-signed certificate authority for the Production |
| Certificate | `<name>-chronicle-tls` | Chronicle's certificate, written as a PKCS#12 keystore for Chronicle and with `ca.crt` for clients |
| Secret | `<name>-chronicle-keystore` | The generated TLS keystore password |
| Secret | `<name>-chronicle-encryption` | The active encryption certificate and any previous certificates Chronicle needs to read stored data, on Chronicle 16.34.0 and later |
| Secret | `<name>-chronicle-credentials` | The generated administrator password and the client applications connect as |
| Secret | `<name>-chronicle-connection` | The connection Secret, reported in `status.connectionSecretName` |
| Secret | `<name>-chronicle-operator` | The client Stage Manager itself connects to Chronicle as, and its connection string. Applications never use it |
| PerconaServerMongoDB, Secret | `<name>-mongodb`, `<name>-mongodb-connection` | A managed database and the connection Chronicle reads from it |
| StatefulSet, Service, Secret | `<name>-neo4j` | A managed graph, its address and its generated password |

Secrets that hold a generated value are written once and kept: the administrator, the applications' client, the operator client and the graph keep their credentials across reconciliations and restarts of the operator.

No backup holds these Secrets. [Copy the ones a restore needs](./keys-and-erasure.md#secrets-a-restore-needs) before you delete a Production.

Chronicle is applied only once its certificate is issued and its database is ready, so it never starts without them.

## Connect an application

The connection Secret holds everything an application needs, and an application needs nothing else:

| Key | Holds |
| --- | --- |
| `connectionString` | `chronicle+srv://<client>:<secret>@<name>-chronicle.<namespace>.svc.cluster.local` |
| `clientId`, `clientSecret` | The client Chronicle bootstraps for applications |
| `ca.crt` | The certificate authority Chronicle's certificate chains to |

A Performance uses it through `productionRef`; see [Run an application with a Performance](./performance.md). Any other application mounts the Secret and reads `connectionString`. To validate Chronicle's certificate, mount `ca.crt` as well, set `Cratis__Chronicle__Tls__CaCertificatePath` to its path and add `skipTlsValidation=false` to the connection string.

Stage Manager does not use the applications' connection Secret: it reads backup-download requests and the recovery certificate, and publishes Understudy and watchdog facts, through its own client and only once `OperatorClientReady` is `True`. The operator Chronicle client validates the Production certificate authority from `ca.crt` in `<name>-chronicle-tls`. An Understudy that targets an external Chronicle continues to use its configured connection Secret.

`OperatorClientReady` is `True` only after the replicas are ready and the operator credential authenticates. If the operator Secret is deleted, Chronicle's bootstrap does not replace the registered credential with the newly generated one. Restore the registered `clientSecret` in `<name>-chronicle-operator` to recover; Stage Manager reports `AuthenticationUnverified` until it can verify the credential. This condition does not change application credentials or the Production's phase.

`status.chronicleAddress` is the same address without credentials.

## Replicas and versions

One replica runs with Chronicle's default single-node clustering. Above one, the replicas form one Orleans cluster through the database: `MongoDB` clustering on MongoDB storage and `Sql` clustering on PostgreSQL or SQL Server, with the Production's name as the cluster and service id and each pod advertising its own address. Scaling from 1 to 3 restarts the replica it has and starts two more in the same cluster.

The first reconcile after upgrading Stage Manager adds the operator client and restarts Chronicle once, one replica at a time. Until the rollout finishes, the operator features that use this client wait and retry. Application credentials and configuration are unchanged, but a single-replica Production has a short Chronicle outage during the restart.

## Database

`database.kind` is the engine Chronicle stores its events in:

| Kind | Mode | Chronicle storage type |
| --- | --- | --- |
| `MongoDB` (default) | `Managed` or `External` | `MongoDB` |
| `PostgreSql` | `External` only | `PostgreSql` |
| `SqlServer` | `External` only | `MsSql` |

### External

An `External` database takes its connection string from the Secret named by `database.connectionSecretName`, under the key `connectionString`. Stage Manager creates no database resource for it.

### The System database name

Chronicle 19.117 renamed the databases named `System` to `_system`, and the kernel refuses to start when the System event store is empty under the configured name but holds events under `System`. An installation that predates it sets `database.systemDatabaseName: System` to keep its data where it is. Leave it empty for a new installation.

### Managed

A `Managed` database is a `PerconaServerMongoDB` run by the Percona operator, with these defaults:

| Setting | Default | Meaning |
| --- | --- | --- |
| `members` | `1` | `1` for development, `3` or `5` for production. One member is accepted through the Percona operator's replica-set-size flag |
| `oneMemberPerNode` | `true` | Run each member on its own node. Set `false` on a single-node cluster, such as kind |
| `memoryLimit` | `8Gi` | The memory limit of each member |
| `memoryRequest`, `cpuRequest`, `cpuLimit` | none | What each member requests, and its CPU limit. A member that requests nothing is the first evicted and shares CPU by weight |
| `wiredTigerCacheSizeRatio` | the operator's | The WiredTiger cache as a share of the memory limit minus 1 GB, above 0 and below 1. Percona's default of 0.5 gives a small cache at a small limit |
| `tcmallocReleaseRate` | `16777216` | Bytes per second at which MongoDB returns freed allocator memory to the operating system. MongoDB 8.0 never releases it when this is 0, and members were measured holding 2.4-3.3 GiB of free pages on top of the cache. 0 leaves MongoDB's default |
| `setParameters` | none | Further `mongod` `setParameter` values, by name. Integers and booleans are written as such, anything else as a string |
| `storageSize`, `storageClassName` | `10Gi`, the cluster's default | The volume of each member |
| `nodeSelector` | none | The node labels the members must match |
| `image` | `percona/percona-server-mongodb:7.0.14-8` | Pinned. Automatic upgrades are off |

TLS between the members is disabled: when cert-manager rotates the certificate authority, the Percona operator otherwise restarts the replica set in a loop. The members are only reachable inside the cluster.

Stage Manager waits for the Percona operator to report the database `ready`, then composes Chronicle's connection from the database administrator the Percona operator created into `<name>-mongodb-connection`.

`metrics.enabled` runs one `percona/mongodb_exporter` (`metrics.image`, pinned by default) per member, as a Deployment of its own so that adding it never rolls a `mongod`. Each connects directly to its own member as the Percona-managed `clusterMonitor` user, read from the users Secret into the environment, and serves `/metrics` on port 9216 with the `prometheus.io/*` scrape annotations on its pod. Only the diagnostic data and replica set status collectors run, because Chronicle creates a database per event store and namespace and per-database series would grow without bound. `metrics.nodeSelector` places them. Turning `metrics.enabled` off later leaves the Deployments in place; delete them.

`backup.enabled` runs the Percona Backup for MongoDB agent (`backup.image`, pinned by default) next to every member. Without a storage it only makes the database ready to be backed up.

`backup.storage` attaches the object storage the agent writes physical backups to. It uses the PBM `minio` storage type, which works against any S3 compatible storage; PBM's own `s3` type fails against some providers (UpCloud Object Storage answers its uploads with `XAmzContentSHA256Mismatch`). The bucket is addressed by path, so `endpoint` needs no wildcard DNS.

| Setting | Meaning |
| --- | --- |
| `bucket` | The bucket. Empty attaches no storage |
| `endpoint` | The storage endpoint, with or without `http://` or `https://`; without a scheme it is reached over TLS |
| `region` | The region of the bucket; empty leaves it to the storage |
| `prefix` | Where the backups are kept in the bucket; `pbm` by default |
| `credentialsSecretName` | A Secret in the Production's namespace with the keys `AWS_ACCESS_KEY_ID` and `AWS_SECRET_ACCESS_KEY` |
| `tasks` | `name`, `schedule` (cron) and `keep` for each schedule; empty uses hourly (24 kept), daily (7), weekly (4) and monthly (12) |

A storage needs a Managed database with `backup.enabled`. The Production stays `Blocked` until the credentials Secret has both keys.

## Maximum backup age

Set `backupMaxAgeDays` to cap data and key retention for every [Understudy](./understudy.md) of this Production:

```yaml
spec:
  backupMaxAgeDays: 35
```

The Understudy uses the smaller of its own maximum age and this cap for pruning and for the bucket expiry rule where supported. The cap must be at least 1 day. It never lengthens retention: a cap above 35 does not change an Understudy left at its default of 35. Omit the cap to leave each Understudy's maximum age unchanged. This setting does not apply to physical backups under `spec.database.backup`.

**Lowering the cap can permanently delete older backups.** The Understudy applies the shorter expiry rule on its next reconcile (within about five minutes), and the pruner uses the shorter age on the next backup run. The storage provider may take time to process expiry. Raising the cap later does not bring deleted backups back.

## Vault

`vault.mode` says where Chronicle keeps the keys of the personal data it encrypts:

| Mode | Meaning |
| --- | --- |
| `None` (default) | In Chronicle's database. A backup of the database then brings back keys that were erased, so use a Vault when erasure must survive restores |
| `Managed` | A HashiCorp Vault that Stage Manager runs, named `<name>-vault` |
| `External` | A Vault you run: `vault.address` and a token in the Secret `vault.tokenSecretRef`, under the key `token` unless `key` is named |

Chronicle is configured for Vault compliance storage automatically, and always gets its token from a Secret (`VAULT_TOKEN`), never as a value. A Production does not start Chronicle until its Vault is ready (`VaultReady`).

### Moving to a Vault

A Production that ran with `mode: None`, or a restore of one, holds its keys in the database. Set `vault.migrateFromDefaultStorage: true` and Chronicle keeps serving those keys and copies each into Vault as it is read, so nothing is lost on the way. Remove it once every key has been read through.

### Managed Vault

`vault.managed.tier` chooses the shape:

| Tier | Nodes | Storage | Token of Chronicle |
| --- | --- | --- | --- |
| `Development` (default) | 1 | file | the root token |
| `Production` | 3 | Raft, so one node can be lost | a periodic token whose policy reaches only Chronicle's key paths (`secret/data/k1/*` and the few paths the Chronicle documentation lists), renewed hourly |

`storageSize` (default `1Gi`), `storageClassName` and `image` (pinned by default) are settings too. KV v2 is mounted at `secret/`.

A helper container next to every node initializes Vault once (the first node), keeps the unseal or recovery key and the root token in the Secret `<name>-vault-keys`, keeps the node unsealed, and writes the token Chronicle uses to `<name>-vault-chronicle` as its last step. The helper runs as a ServiceAccount of its own whose Role only reads and creates Secrets. Protect `<name>-vault-keys` like the Vault itself: whoever can read it can read every key.

The helper initializes Vault only when Vault answers that it is not initialized, neither `<name>-vault-keys` nor `<name>-vault-chronicle` exists, and the API server accepts creating the keys Secret. When it cannot tell, it waits. If Vault has returned its key but the Secret cannot be stored, the helper keeps the key in memory and retries. Do not delete that pod until the Secret exists, because the key is nowhere else; the helper's log says why it is failing.

An existing Secret therefore stops a new, empty Vault from being initialized, for instance when the Vault volumes were removed and the Secrets were not. While every node answers that it is not initialized, `VaultReady` is false with the reason `SecretsFromEarlierVault` and names the Secrets in the way. If Stage Manager cannot reach the nodes, the reason stays `NotReady` and the helper's log says why. To continue, restore the volumes of the earlier Vault. If its data is not needed, keep a copy of each Secret named and remove it. A Vault whose volumes and Secrets are both kept unseals as before, also when the Production is created again. A single node of three that lost its volume waits for its peers and joins them again.

Upgrading Stage Manager can change the helper's script, which restarts the Vault nodes; a Vault with a single node is unavailable while it restarts. With `KubernetesSecret` unsealing, a restarted node comes back only if `<name>-vault-keys` holds the right key, so check that the Secret exists before you upgrade.

`vault.managed.unseal.mode` chooses how Vault is unsealed whenever it starts:

| Mode | Meaning |
| --- | --- |
| `KubernetesSecret` (default) | The helper unseals each node with the key in `<name>-vault-keys` |
| `CloudKeyService` | A cloud key service unseals Vault: `cloud.provider` is `Aws` (`region`, `kmsKeyId`, optionally `endpoint`), `Azure` (`vaultName`, `keyName`, optionally `tenantId`) or `Google` (`project`, `region`, `keyRing`, `cryptoKey`), in `cloud.settings`. `cloud.credentialsSecretName` is a Secret whose keys become the provider's environment variables; leave it empty to use workload identity |
| `TransitVault` | A second Vault outside the cluster unseals it: `transit.address`, `transit.keyName`, `transit.mountPath` (default `transit`) and `transit.tokenSecretRef` |

```yaml
vault:
  mode: Managed
  managed:
    tier: Production
    unseal:
      mode: CloudKeyService
      cloud:
        provider: Aws
        settings:
          region: eu-west-1
          kmsKeyId: arn:aws:kms:eu-west-1:111122223333:key/example
        credentialsSecretName: vault-aws
```

With a cloud key service or a transit Vault, Vault is initialized with a recovery key, which the helper keeps in `<name>-vault-keys`. Settings that end up in the Vault configuration may only hold letters, digits and `. _ : / @ = , + - ` and spaces.

Use the optional AWS `endpoint` for emulators and private endpoints. It must be an absolute HTTP or HTTPS URL with a host and no user info, query or fragment. Vault sends its seal key to this address to be encrypted, so use HTTPS for anything but a local emulator.

When `endpoint` or `transit.address` uses plain HTTP, the condition `VaultUnsealOverTls` is false with the reason `PlainHttp`. It is a warning: the Production still runs, and the message names the field but not the address. The condition is left out when the spec names no such address.

Anyone who can edit a Production decides where Vault sends its seal requests, and Stage Manager does not restrict the address. To restrict it, use an admission policy on Productions and a NetworkPolicy that limits egress from the Vault pods.

Adding, changing or removing `endpoint` restarts the Vault nodes one at a time. Before you change it, check that the cluster can reach the new address and that it serves the same KMS key. If it does not, the restarted node stays sealed and the rollout stops there; a Vault with a single node is then unavailable. Stage Manager reports `VaultReady` as false but does not roll the change back. To recover, restore the previous `endpoint`, and delete the sealed pod if Kubernetes does not replace it.

Restart tests check that managed Vault comes back unsealed with AWS KMS through LocalStack and with a transit Vault. Azure Key Vault and Google Cloud KMS have not been tested against the real services. Test a restart before relying on either.

Only a token is supported for an external Vault, because Chronicle authenticates with `VAULT_TOKEN`.

## Federation

`federation` makes the Chronicle of a Production take part in [federation](https://github.com/Cratis/Chronicle/blob/main/Documentation/hosting/configuration/federation.md). Nothing is on by default.

| Field | Meaning |
| --- | --- |
| `enabled`, `port` | Opens the federation listener (`Federation:Enabled`), on port `35100` by default, in the container and in a `federation` port of Chronicle's Service. The listener presents Chronicle's certificate |
| `hosted.enabled`, `hosted.publicEndpoint`, `hosted.trustDomain` | Makes Chronicle the certificate authority customers enroll with. Needs `enabled`. The host of `publicEndpoint` is added to Chronicle's certificate |
| `dial.enabled`, `dial.eventStore`, `dial.namespace`, `dial.logicalSource` | Dials the authority this Chronicle enrolled with (`Federation:Dial`). It opens no listener and no port |
| `dial.serve`, `dial.serveEventTypes` | Also produces this Chronicle's public events to the authority over the same connection: a Production with only `dial` set is the sending side of a one-way link. Empty `serveEventTypes` serves every public event type |
| `dial.enrollmentCodeSecretRef` | The Secret holding the enrollment code, under the key `code` unless `key` is named. Mounted as a file |

```yaml
federation:
  dial:
    enabled: true
    eventStore: ledger
    logicalSource: direct
    serve: true
    enrollmentCodeSecretRef:
      name: direct-enrollment
```

The authority still needs a policy that lets this Chronicle in; that is configured on the authority, not here.

## Scheduling and resources

For a cluster that dedicates nodes to the Production, `scheduling` puts Chronicle, a Managed Vault, a Managed graph and the members of a Managed database on them. `database.nodeSelector` and `graph.nodeSelector` win for their own pods. Both are off by default.

```yaml
spec:
  scheduling:
    nodeSelector:
      workload: data
    tolerations:
      - key: workload
        operator: Equal
        value: data
        effect: NoSchedule
  resources:            # the Chronicle container
    requests: { cpu: 500m, memory: 1Gi }
    limits: { memory: 1536Mi }
```

## Graph

`graph` gives the Production a Neo4j that graph projections land in.

| `graph.mode` | What happens |
| --- | --- |
| `None` (default) | No graph. The kernel's Neo4j settings are left unset |
| `Managed` | Neo4j Community in a StatefulSet, with a persistent volume and a generated password |
| `External` | A Neo4j server elsewhere. `graph.credentialsSecretName` names a Secret with its bolt URI under `server` and its password under `password`; `graph.userName` is the user, `neo4j` by default. No Neo4j resource is created |

`graph.edition` is `Community` (default) or `Enterprise`:

- **Community** has one user database, so the kernel stores every graph of every event store in it (`databaseMode: Single`). A managed graph is always Community.
- **Enterprise** gives each event store and namespace its own database (`databaseMode: PerNamespace`), prefixed by `graph.databasePrefix`, the name of the Production by default, so several Productions can share one server.

A managed graph takes `storageSize` (`10Gi`), `storageClassName`, `nodeSelector` and `image` (`neo4j:5.26.0-community`, pinned), as a managed database does.

The Neo4j password is never written into the spec, the status, a condition or an environment value: it is mounted from its Secret. The condition `GraphReady` says whether the graph is ready.

## Named sinks

Applications can name the sink a read model or graph is stored in. The model only names the sink; the Production maps each name to storage, the way an environment maps its keys.

```yaml
spec:
  database:
    kind: MongoDB
    mode: Managed
  graph:
    mode: Managed
  sinks:
    readModels: reporting          # optional; empty keeps the database
    graphs: people                 # optional; empty keeps the graph of the Production
    configurations:
      - name: reporting
        kind: PostgreSql           # MongoDB | PostgreSql | SqlServer | Neo4j
        connectionSecretRef:
          name: reporting-pg       # key defaults to connectionString
      - name: people
        kind: Neo4j
        graphRef: managed          # the Production's managed graph, or a connectionSecretRef
```

| Field | Meaning |
| --- | --- |
| `readModels` | The sink read models are stored in when they name none. Must be `MongoDB`, `PostgreSql` or `SqlServer` |
| `graphs` | The sink graphs are stored in when they name none. Must be `Neo4j` |
| `configurations[].name` | The name applications use: letters and digits, separated by single hyphens or underscores. Unique without regard to case |
| `configurations[].kind` | `MongoDB`, `PostgreSql` or `SqlServer` for read models, `Neo4j` for graphs |
| `configurations[].connectionSecretRef` | The Secret, in the namespace of the Production, holding the connection string, or the bolt URI of a Neo4j server |
| `configurations[].graphRef` | A Neo4j sink only: `managed`, the Production's own graph, which needs `graph.mode: Managed` |

Each configured sink has a condition, `SinkConfigured.<name>`. A duplicate name, an unknown kind, a SQL or MongoDB sink without `connectionSecretRef`, a Neo4j sink without exactly one of `connectionSecretRef` and `graphRef`, and a Secret that does not exist or lacks its key each make that condition false with a message naming the sink, and the Production `Blocked`.

## The kernel configuration

From a valid spec, Stage Manager derives Chronicle's configuration:

| Setting | From |
| --- | --- |
| `Cratis__Chronicle__Storage__Type` | `database.kind` |
| `Cratis__Chronicle__Storage__ConnectionDetailsFile` | The database's connection, mounted as a file |
| `Cratis__Chronicle__Neo4j__ServerFile`, `…__PasswordFile` | The graph's bolt URI and password, mounted as files |
| `Cratis__Chronicle__Neo4j__UserName`, `…__DatabaseMode`, `…__DatabasePrefix` | The graph's user, `Single` or `PerNamespace`, and the prefix on Enterprise |
| `Cratis__Chronicle__Sinks__ReadModels`, `Cratis__Chronicle__Sinks__Graphs` | `sinks.readModels`, `sinks.graphs` |
| `Cratis__Chronicle__Sinks__Configurations__<name>__Type` | `MongoDB`, `SQL` for `PostgreSql` and `SqlServer`, or `Neo4j` |
| `Cratis__Chronicle__Sinks__Configurations__<name>__ConnectionDetailsFile` | A MongoDB or SQL sink's connection, mounted as a file |
| `Cratis__Chronicle__Sinks__Configurations__<name>__ServerFile` | A Neo4j sink's bolt URI, mounted as a file. A sink on the managed graph also gets its `PasswordFile`, `UserName` and `DatabaseMode` |

A Production with no `sinks` and no graph sets only the storage type and its connection file.

Connections are never written into the spec, the status or an environment value. Each is mounted from its Secret into `/run/secrets/chronicle`, as a file named after the setting it holds, such as `/run/secrets/chronicle/Cratis__Chronicle__Storage__ConnectionDetails`. The kernel reads the file through the matching `…File` setting, once, at startup. Stage Manager sets only the `…File` form, never the value itself: Chronicle refuses to start when both are set.

The Neo4j `ServerFile` settings, and `PasswordFile` on the top-level `neo4j` section, need the Chronicle release that contains [Cratis/Chronicle#5771](https://github.com/Cratis/Chronicle/issues/5771). An older kernel ignores them and finds no graph.

The TLS and encryption certificate passwords, the administrator password and the client secrets reach Chronicle as environment variables that reference their Secrets, so their values never stand in the StatefulSet.

## Chronicle encryption certificate

On Chronicle 16.34.0 and later, `<name>-chronicle-encryption` holds the certificate that protects stored webhook credentials and signing keys, Data Protection keys, and the credentials Chronicle uses to sign and encrypt tokens. The TLS certificate in `<name>-chronicle-tls` still secures connections and the federation listener. TLS renewal does not change the encryption Secret or restart Chronicle. On Chronicle earlier than 16.34.0, Stage Manager leaves Chronicle using the TLS keystore for both purposes and reports `ChronicleTooOld` without blocking it.

Back up the encryption Secret with the data and restrict access to it. Deleting the Production does not delete it. Without the certificates and passwords in it, data they protect is permanently unreadable.

If you create a deleted Production again, cert-manager can still have `<name>-chronicle-tls` while its password is gone. `CertificatesReady` then reports `KeystorePasswordMissing`. If `EncryptionCertificateReady` is true with the reason `Available`, remove `<name>-chronicle-tls` to have a new TLS certificate issued. Keep `<name>-chronicle-encryption`.

### Before upgrading an existing Production

Upgrading Stage Manager starts this by itself for a Production on Chronicle 16.34.0 or later: it copies the TLS keystore and rolls out Chronicle. Do these checks before you upgrade Stage Manager, and do not upgrade while the TLS certificate is about to be renewed. If it is renewed before the rollout completes, add the renewed keystore and its password as the next previous pair.

1. Check Chronicle's startup log for `Encryption-certificate ring loaded with N certificate(s), active key id <thumbprint>`. If the log is not available, use `activeKeyId` from `GET /diagnostics/encryption-certificates`.
2. Compare that thumbprint with the certificate in the current TLS Secret. This command prints only the public certificate's fingerprint:

   ```bash
   kubectl get secret <name>-chronicle-tls -n <namespace> -o jsonpath='{.data.tls\.crt}' \
     | base64 -d | openssl x509 -noout -fingerprint -sha1
   ```

3. If they match, Stage Manager copies the existing keystore and password to `previous-0` before applying any Certificate changes, then configures Chronicle to use the new active entry. If they differ, do not restart Chronicle yet. Recover the old TLS keystore and its matching password from backup. Before upgrading, create a complete `<name>-chronicle-encryption` with a new active pair, the recovered pair as `previous-0`, and the current pair as `previous-1`. If there is no old copy, identify the webhook credentials that need re-entering while the running instance can still read them. Data protected by the missing certificate cannot be recovered from the renewed certificate.

Treat the upgrade as one-way. Once the encryption Secret exists, Stage Manager does not allow Chronicle to be lowered below 16.34.0. An older Stage Manager ignores the encryption Secret, so data protected after the upgrade is unreadable while that version runs and TLS renewal can cause the same loss again. The Secret stays; upgrading again makes its data readable. During the upgrade rollout, nodes that have not restarted cannot validate tokens issued under the new certificate. That ends when the rollout completes.

### Replace the encryption certificate before it expires

Stage Manager does not renew the encryption certificate. Replace it before its ten-year validity ends, or Chronicle can stop starting. Move `active.p12` and `active.password` to the next contiguous `previous-<n>.p12` and `previous-<n>.password` pair. Set `active.p12` and `active.password` to the new pair in the same Secret update. Keep every previous pair that stored data or a restorable backup still needs. Once Stage Manager has reconciled the new projection, run `kubectl rollout restart statefulset/<name>-chronicle -n <namespace>` so every Chronicle pod reads the new settings.

## Status

| Field | Meaning |
| --- | --- |
| `phase` | `Blocked` when nothing is applied, `Progressing` while something is not ready, `Ready` when Chronicle, its database and its graph are |
| `version` | The Chronicle version last applied to the StatefulSet, even if the rollout is not ready |
| `chronicleAddress` | The `chronicle+srv://` address of Chronicle |
| `connectionSecretName` | The connection Secret, once the certificate authority is issued |
| `database`, `graph`, `vault` | The database kind and mode, the graph mode and edition, and the vault mode and tier, the Production runs with |
| `conditions` | `SpecValid`, `VaultSupported`, `DatabaseModeUnchanged`, `GraphModeUnchanged`, `VaultModeUnchanged`, `CertManagerInstalled`, `SinkConfigured.<name>` per sink, `FederationConfigured` when the Production dials out and its enrollment code is missing, `CertificatesReady`, `EncryptionCertificateReady`, `DatabaseReady`, `GraphReady`, `VaultReady` with a Vault, `VaultUnsealOverTls` when a managed Vault unseals through an address in the spec, `ChronicleVersionForProduction` when the spec asks for a development tag (`DevelopmentVersion` warns; `DevelopmentVersionRefused` blocks), `ConnectionAvailable`, `ChronicleReady` and `OperatorClientReady` |

`EncryptionCertificateReady` reports `Incomplete` when a required entry is missing from `<name>-chronicle-encryption`, or `KeystorePasswordMissing` when Stage Manager cannot copy an old TLS keystore without its matching password. Restore the missing entry or the original TLS password Secret from backup. Only discard the old TLS keystore if the data it protects is not needed. `Missing` means Chronicle's StatefulSet references the encryption Secret but the Secret is gone. Restore it from a copy, and keep the version at 16.34.0 or later. Only if the protected data is not needed, delete the Chronicle StatefulSet so Stage Manager can generate a new certificate. `DowngradeNotSupported` means the Secret exists and the requested version is earlier than 16.34.0. Set the version back to 16.34.0 or later. Stage Manager does not replace the Secret or start a new Chronicle rollout in any of these cases.

A Production is never half configured. An invalid spec, a missing Secret, a missing operator or a refused version or configuration makes it `Blocked`, and nothing is applied until it is resolved. For `DevelopmentVersionRefused`, use a production tag or, if the condition names a previous version, set `version` back to it.

## Changes that are refused

Changing `database.kind`, `database.mode`, `graph.mode`, `graph.edition`, `vault.mode` or `vault.managed.tier` on a Production that runs would leave its data or its keys behind, so it is refused: the Production is `Blocked` with `DatabaseModeUnchanged`, `GraphModeUnchanged` or `VaultModeUnchanged` false, naming the field and what it runs with. Set the field back, or create a new Production.

## Performances check and read their sinks

A Performance on a Production lists the sinks its application uses in `application.sinks`. It is `Blocked` with the condition `SinksMapped` false, naming each sink the Production does not configure, before Chronicle would refuse the registration at run time. See [Run an application with a Performance](./performance.md#sinks).

The Production also gives the application the read side of what it uses, so queries read where the kernel writes:

| Sink or graph | What the application gets |
| --- | --- |
| A `MongoDB` sink | Its `connectionSecretRef` key, mounted as `/run/secrets/sinks/<name>`, and `Cratis__MongoDB__Sinks__<name>__ServerFile` naming it |
| The graph of the Production | The `Cratis__Neo4j__…` settings of Cratis.Arc.Neo4j, when the application sets `application.graph` or uses a Neo4j sink with `graphRef: managed` |
| A `PostgreSql` or `SqlServer` sink, or a Neo4j sink on another server | Nothing: Cratis Arc cannot read it. The condition `SinksReadable` is false as a warning, and the Performance still runs |

The Performance mounts these Secrets from its own namespace, so create it in the namespace of the Production. When one is not there, it is `Blocked` with `SinksBound` or `GraphBound` false, naming the Secret; nothing is copied between namespaces. Reading a named MongoDB sink needs the Cratis Arc release with [Cratis/Arc#3770](https://github.com/Cratis/Arc/issues/3770).
