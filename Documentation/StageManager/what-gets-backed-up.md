---
title: What gets backed up
description: Explains which databases an Understudy backs up for a Production, how Chronicle's database names map to its claims, how declared databases work and what happens to databases no rule claims.
---

An [Understudy](./understudy.md) does not back up "the Production" as one object. Each run asks Chronicle which event stores and namespaces it holds, works out which databases belong to them from their names, and dumps each of those databases with `mongodump`. This page explains how it decides.

## The names it looks for

For every event store and namespace Chronicle holds, the run claims these databases by name:

| Database | Name | Backup type |
| --- | --- | --- |
| The cluster database | `chronicle+main` | `Cluster` |
| An event store | `<store>+es` | `EventStore` |
| The events of a namespace | `<store>+es+<namespace>` | `Events` |
| The read models of a namespace | `<store>` for the `Default` namespace, otherwise `<store>+<namespace>` | `ReadModels` |

The System event store is named `_system` in these names, not `System`, unless Chronicle was configured with another name for it.

`databasePrefix` is the prefix Chronicle was configured to give its databases, such as `prod-`. It is put in front of each of the names above. It is not put in front of the names you declare in `databases`.

A database is dumped only when it exists. A claimed database that does not exist, such as the read models of a namespace that has none, is left out of the run.

## Declared databases

`databases` lists databases besides Chronicle's. A name is used as written, and it can be a pattern:

| Entry | Claimed |
| --- | --- |
| `orleans` | Once for the Production |
| `{eventStore}+jobs` | Once for every event store |
| `{eventStore}+jobs+{namespace}` | Once for every namespace of every event store |

`{eventStore}` and `{namespace}` stand for the names Chronicle reports. Declared databases have the backup type `Database`, and their files are named `Database-<name>.archive.gz`.

## The order of the claims

The run claims databases in this order: the cluster database, then for each event store its database, and for each of its namespaces the events and the read models, and last the databases you declared. A database is claimed once. The first rule that names it wins.

## Databases no rule claims

A database on the Production's database server that no rule claims, and that the server does not own, is **unclaimed**. It is **not backed up**. Declare it in `databases` or accept that it is not.

`admin`, `local` and `config` belong to the database server and are excluded from the unclaimed list. That exclusion does not block an explicit claim in `databases`. Leave these server-owned databases out of `databases` unless you intend to claim them.

The data backup run writes what it found as `<production>/plan.json` beside the backups. The operator reads that file and puts the names in the Understudy's `status.unclaimed`. The Prometheus gauge `showrunner_understudy_unclaimed_databases` counts them for each Production. With a `Volume` storage the operator does not read the volume, so `status.unclaimed` is empty there. The gauge is an operator metric, see [how Stage Manager works](./how-stage-manager-works.md#metrics).

A new database appears in the report after the next data backup run.

## Keys

Where the encryption keys of Chronicle are backed up depends on the Production's Vault:

- **With a Vault**, the keys are in the Vault, not in a database that the data backup dumps. They are backed up separately, per namespace, only if the Understudy has `keys` configured. See [keys and erasure](./keys-and-erasure.md).
- **Without a Vault** (`vault.mode: None`), the keys are in Chronicle's database, and travel inside the `Events` backup. See [the Vault modes of a Production](./production.md#vault). Restoring such a backup also restores keys that were erased, which is why erasure that must survive restores needs a Vault.

Neither backup holds the Kubernetes Secrets of the Production, such as its encryption certificate and federation key. Keep your own encrypted copy of the [Secrets a restore needs](./keys-and-erasure.md#secrets-a-restore-needs).
