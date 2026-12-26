---
title: Stage Manager
description: Run Cratis applications with Showrunner's Stage Manager Kubernetes operator, using Performance resources for environment, AuthProxy and Ante deployment.
---

Stage Manager is the Kubernetes operator of Showrunner. Unlike the other parts it is not a library an application hosts: it is a service you install in a cluster, and it owns the custom resources of the `showrunner.cratis.io` API group, version `v1alpha1`.

| Resource | What it is | State |
| --- | --- | --- |
| `Performance` | One application running in one Cratis environment, with its AuthProxy, when it has onboarding its own Ante, and when it asks for one its own Cratis Identity. The application can be a published Stage application, and can have a lifetime | Reconciled |
| `Production` | [Chronicle for one or more applications](./production.md): TLS, an external or managed database, an optional Neo4j graph, named sinks and a connection Secret | Reconciled |
| `Understudy` | [How a Production is backed up](./understudy.md): scheduled database and key backups to object storage, with manifests and retention | Reconciled |
| `Restore` | Brings a backup back | Schema only |
| `Rehearsal` | Proves that backups restore | Schema only |
| `BackstagePass` | Who may use the Stage Manager API | Schema only |
| `ControlRoom` | An outbound connection to a control plane | Reconciler. See [the control room](./control-room.md) |

The custom resource definitions are generated from the C# types in `Source/DotNET/StageManager`; there is no hand-written CRD. Schema-only resources can be created and read, and nothing acts on them yet.

Start by [installing the operator](./install.md), then prepare the [environment and secrets](./environments-and-secrets.md) it will resolve for your application. With those inputs ready, choose one application path:

- [Run an application with a Performance](./performance.md) when you have an application image and a Chronicle connection. This guide also explains the resources, status, AuthProxy and Ante configuration shared by Performances.
- [Run Chronicle with a Production](./production.md) when your applications need a Chronicle in the cluster. A Performance then connects to it through `productionRef`.
- [Back up a Production with an Understudy](./understudy.md) when a Production must be recoverable. It schedules backups of its databases and keys to object storage.
- [Watch a cluster with the watchdog](./watchdog.md) when the operator should check what the cluster runs and publish what changed. It is a setting of the operator, not a resource.
- [Run a published Stage application](./published-stage-applications.md) when you have an exported Stage package to run on the generic Stage runtime. This path covers its storage and sign-in requirements, releases and rollbacks, and the lifetime and usage reference used by both paths.

Understand and look up:

- [How Stage Manager works](./how-stage-manager-works.md): the operator, what it owns, the Understudy jobs, the watchdog and metrics.
- [Helm values](./helm-values.md): every value of the chart, with the Pulumi argument that sets it.
- [What gets backed up](./what-gets-backed-up.md): which databases an Understudy claims, and what happens to those no rule claims.
- [The backup catalog](./backup-catalog.md): the layout, the manifest, the backup types and retention.
- [Keys, erasure and backups](./keys-and-erasure.md): where the keys live and how the key backup treats them.
- [Set up object storage for backups](./object-storage.md): S3, Azure Blob and Volume, their credentials and the bucket rules.

If a C# Pulumi program deploys your cluster, [declare these resources with Pulumi](./pulumi.md) instead of writing YAML: the `Cratis.Showrunner.StageManager.Pulumi` package has a typed component for each of `Production`, `Performance` and `Understudy`, writes the Secrets they name, and installs the operator itself with `StageManagerOperator`.
