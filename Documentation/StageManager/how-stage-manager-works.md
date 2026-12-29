---
title: How Stage Manager works
description: Explains the Stage Manager operator process, the resources it reconciles, what it owns, how Understudy jobs, the watchdog and metrics fit in, and what is not part of the operator on main.
---

This page explains how the Stage Manager operator is put together, so that what you see in the cluster makes sense. To install it, start with [installing the operator](./install.md).

## One process, one API group

Stage Manager is a single operator process. It watches the custom resources of the `showrunner.cratis.io` API group, version `v1alpha1`, and reconciles them. The custom resource definitions are generated from the C# types of the operator. There is no hand-written CRD.

Four kinds have a reconciler: `Performance`, `Production`, `Understudy` and `ControlRoom`. `Restore`, `Rehearsal` and `BackstagePass` are schema only. You can create and read them, and nothing acts on them. See the [overview](./index.md).

Each reconciler works out what the resource should be, creates or updates the Kubernetes resources for it and writes the result to the status of the resource. The operator is allowed to do this only where the chart grants it. See [what the operator may do](./install.md#what-the-operator-may-do).

## What a resource owns

Deleting a `Performance`, `Production` or `Understudy` lets Kubernetes remove the resources it owns. The following are deliberately kept:

- The volumes of a managed database or graph of a Production are kept. See [what Stage Manager creates](./production.md#what-stage-manager-creates).
- The volumes of a managed Vault of a Production are kept, and so are the Secrets `<name>-vault-keys` and `<name>-vault-chronicle`. See [Managed Vault](./production.md#managed-vault).
- The Secret `<name>-chronicle-encryption` is kept with the Production data it protects. See [Chronicle encryption certificate](./production.md#chronicle-encryption-certificate).
- Backups in object storage are never deleted by deleting an Understudy. See [the Understudy](./understudy.md).

## Understudy jobs

An Understudy is turned into CronJobs, and the jobs they start run the operator's own program in the Understudy image (`cratis/showrunner-understudy-image` by default, set by `understudy.image` in the chart). The program is started as `understudy backup`, `understudy keys` or `understudy vault-snapshot`. It reads its work from its environment and exits non-zero when it fails. The image carries `mongodump`.

So the operator reconciles and reads, and the jobs do the dumping. The operator does not take backups itself. What the jobs write is described in [what gets backed up](./what-gets-backed-up.md) and [the backup catalog](./backup-catalog.md).

## One replica

Run one replica of the operator. The chart refuses a `replicaCount` above 1. Set it to 0 to stop the operator.

The reason is that the operator does not elect a leader: it starts KubeOps with its default settings, and the leader election type of those settings is `None`. Every replica would act on the same resources, and none would be a standby. The chart still grants the operator rights on Leases in its own namespace, which it does not use.

For the same reason an upgrade tells the old pod to stop before it creates the new one. The old pod can still be finishing its work for a short time while the new one starts. Control rooms can be disconnected until the new operator is running.

If Helm installed the chart and another tool takes over with server-side apply, Kubernetes reports a field conflict with `helm`; let that tool take the fields, for example with `kubectl apply --server-side --force-conflicts`.

## The watchdog

The watchdog is configuration of the operator, not a resource. With `watchdog.enabled` the operator schedules a CronJob in its own namespace that checks the cluster and leaves a report, and publishes what changed as facts. See [Watch a cluster with the operator's watchdog](./watchdog.md).

## Image retention

With `imageRetention.enabled` the chart also installs a DaemonSet that runs the watchdog job image in its image retention mode on each node, to remove the images of old versions of the Performances. It is not a resource the operator reconciles: the operator only writes the retention of a Performance on its Deployments. See [image retention](./image-retention.md).

## Metrics

The operator serves Prometheus metrics at `/metrics` on `metrics.port`, which is 9090 by default. A port of `0` turns them off. There are five, all of them about Understudies:

| Metric | What it tells |
| --- | --- |
| `showrunner_understudy_backups_total` | Backup runs, by outcome |
| `showrunner_understudy_last_backup_timestamp_seconds` | When the latest backup of a type was taken |
| `showrunner_understudy_last_backup_size_bytes` | The size of the latest backup of a type |
| `showrunner_understudy_healthy` | 1 when the latest backup run succeeded |
| `showrunner_understudy_unclaimed_databases` | The number of databases no backup rule claims |

They carry the Production, the kind of job, the type of backup or the outcome, and never a tenant or a person.

## Facts and the Chronicle outbox

When an Understudy has `reporting`, the operator appends the facts of its backups, such as `UnderstudyBackupTaken` and `BackupFailed`, to the outbox of an event store of the Chronicle the Production runs. The Chronicle's own link to the operator carries them. Stage Manager exposes nothing for the operator to call and dials nothing itself. A fact that cannot be appended stays unreported and is tried again on the next pass. Without `reporting`, the facts are only Kubernetes events and metrics. The fields are in [the Understudy](./understudy.md).

The watchdog publishes its facts the same way when its `reporting` is set.

## What is not here

- There is no HTTP API of Stage Manager and no C# client on main.
- Nothing restores a backup yet. `Restore` is schema only.
