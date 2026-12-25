---
title: Watch a cluster with the operator's watchdog
description: Turn on the watchdog in the Stage Manager operator's configuration and it checks what the cluster runs on an interval, and publishes only what changed as facts through Chronicle.
---

The Stage Manager operator can run a watchdog for the cluster it manages. You turn it on and say how often it looks. The operator creates everything else, and a deployment wires none of it.

This page is about the watchdog the operator owns. The `Watchdog` Pulumi component and the `cratis/showrunner-watchdog-image` image described in [Operations](../Operations/index.md) are a different, older watchdog that you deploy yourself and that delivers alerts to Discord, email and Healthchecks. The two do not conflict.

## What it does

- **Looks on an interval.** A CronJob that the operator creates runs a natively compiled job once per interval. The job starts in milliseconds and needs a few megabytes, so a short interval costs next to nothing.
- **Checks the cluster.** By default it checks pods, nodes, volumes and certificates. Each check reads through the cluster's own API with a service account that can only read.
- **Leaves a report.** The job writes its findings to a ConfigMap and exits. It holds no Chronicle credentials and tells nobody.
- **Publishes changes.** The operator reads the report and publishes facts to the outbox of an event store: `WatchdogFindingRaised`, `WatchdogFindingRecovered` and `WatchdogStatusChanged`. A finding that stays open is published once. A healthy cluster publishes nothing.

Chronicle's log is permanent and replayable, so the watchdog never writes a heartbeat. Whether the watchdog is alive is read from outside the log: a run that did not complete is a `Failing` status, and no completed run for three intervals is `Silent`, both published as `WatchdogStatusChanged` when the status changes.

## Turn it on

With Helm:

```yaml
watchdog:
  enabled: true
  interval: 5m
```

With the Pulumi component:

```csharp
new StageManagerOperator("showrunner", new StageManagerOperatorArgs
{
    Version = version,
    Watchdog = new StageManagerWatchdogArgs
    {
        Interval = "5m",
        Reporting = new StageManagerWatchdogReportingArgs
        {
            ProductionNamespace = "apps",
            ProductionName = "chronicle",
            EventStore = "my-app",
            OperatorAudience = "direct"
        }
    }
});
```

| Setting | Meaning | Default |
| --- | --- | --- |
| `enabled` | Whether the operator schedules the watchdog | off with Helm, on when `Watchdog` is passed to Pulumi |
| `interval` | Whole minutes up to 59 (`5m`) or whole hours up to 23 (`2h`) | `5m` |
| `checks` | `pods`, `nodes`, `volumes`, `certificates`, `node-resources` and `public-urls` (which needs `publicUrls`) | pods, nodes, volumes, certificates |
| `publicUrls` | Addresses the `public-urls` check calls | none |
| `name` | The name facts carry, which says which cluster they are about | the operator's namespace |
| `reporting` | The Production whose Chronicle receives the facts, and the event store | none: the watchdog runs and leaves its report, and nothing is published |

To turn the watchdog off, set `enabled: false` and upgrade: the operator removes the CronJob it created. Do this before uninstalling the chart, because the CronJob belongs to the operator and not to Helm, so an uninstall leaves it behind.

An interval that a cron expression cannot say, such as `90s` or `45h`, is a configuration problem, and so is a check the operator cannot schedule (`cronjobs`, `pbm-backups`, `restore-drill` and `readiness` need settings of their own that the operator does not give the job). The operator logs the problem and does not schedule the watchdog.

## The node resources check

`nodes` reports a condition the kubelet has already set, such as `DiskPressure`. By then pods are being evicted. `node-resources` is the warning before it:

- **A node's disk.** A warning above 80% and critical above 90% of the root disk or of the image disk, whichever is fuller (`node:<name>:disk`). The kubelet starts removing images at 85%.
- **CPU that pods have requested.** A warning when the pods on a node request more than 90% of what it can allocate (`node:<name>:cpu-requests`). A pod that cannot be scheduled for lack of requested CPU just waits while the node itself is nearly idle, which is how a release stalls. A release starts new pods beside the old ones, so a node this full has no room for it.

It is off by default. Add it to `checks` to turn it on. The thresholds are `NODE_DISK_WARNING_PERCENT`, `NODE_DISK_CRITICAL_PERCENT` and `NODE_CPU_REQUESTS_WARNING_PERCENT` in the environment of the job.

## What it may do

The job runs as its own service account.

- It reads pods, nodes and persistent volume claims, and only the other resources that its checks need.
- `nodes/proxy`, the one broad read, is granted only while the `volumes` or `node-resources` check is on. The kubelet's volume and disk statistics are read through it.
- It writes one ConfigMap, its own, and never touches a Secret.
- It does not use the operator's rights. The operator, for its part, has a Role in its own namespace for the CronJob and the ConfigMap of what it has published. That Role is there whether or not the watchdog is on, so turning the watchdog off leaves the operator able to remove the CronJob.

`scripts/stage-manager-chart-checks.sh` renders the chart and fails when any of this widens.

## How the facts reach Direct

The facts are public events appended to the outbox of an event store through the Production's operator client. The link that the environment's one enrollment sets up between its Chronicle and the operator carries them: the Chronicle dials out, and nothing connects in. The policy of that connection must list the watchdog's event types, or they stay in the outbox.

## Findings of a product

The watchdog sees the cluster. It cannot see that a sensor went silent or that a pipeline stopped, and a control plane should not need to know what those mean to react to them. A product states its own problems with two public events from `Cratis.Showrunner.Watchdog.Contracts`, appended to its own outbox:

| Event | Meaning |
| --- | --- |
| `ProductFindingRaised(Product, Key, Kind, Subject, Severity, Summary, FirstSeen)` | A problem appeared, or its severity changed |
| `ProductFindingRecovered(Product, Key, FirstSeen, RecoveredAt)` | The product checked again and it is gone |

It is the shape of a watchdog finding with two fields added. `Kind` is stable across releases and says what sort of problem it is in the product's own vocabulary (`sensor.silent`, `pipeline.stalled`). The control plane matches its policy on it, such as "for `pipeline.stalled`, run the remedy `restart-ingest` at most twice an hour, then tell a person". `Subject` says what it is about, as an identifier. Like the watchdog, a product raises a finding once, and repeats it only when the severity changes. The remedy the policy names is a [remedy CronJob](./control-room.md#remedies-a-product-ships) the product ships, so the product decides what is safe and the control plane only decides when.

As with the watchdog's facts, the policy of the connection must list these event types, or they stay in the outbox.

## Not part of this

The job sends no email or webhook, and it runs no remedies. Whoever reads the facts decides who is told. The checks that need a client library that cannot be compiled natively (`runners`, `agent-harness`), and the ones that need settings of their own, stay with the other watchdog.
