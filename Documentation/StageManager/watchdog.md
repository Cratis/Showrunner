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
| `checks` | `pods`, `nodes`, `volumes`, `certificates` and `public-urls` (which needs `publicUrls`) | pods, nodes, volumes, certificates |
| `publicUrls` | Addresses the `public-urls` check calls | none |
| `name` | The name facts carry, which says which cluster they are about | the operator's namespace |
| `reporting` | The Production whose Chronicle receives the facts, and the event store | none: the watchdog runs and leaves its report, and nothing is published |

To turn the watchdog off, set `enabled: false` and upgrade: the operator removes the CronJob it created. Do this before uninstalling the chart, because the CronJob belongs to the operator and not to Helm, so an uninstall leaves it behind.

An interval that a cron expression cannot say, such as `90s` or `45h`, is a configuration problem, and so is a check the operator cannot schedule (`cronjobs`, `pbm-backups`, `restore-drill` and `readiness` need settings of their own that the operator does not give the job). The operator logs the problem and does not schedule the watchdog.

## What it may do

The job runs as its own service account.

- It reads pods, nodes and persistent volume claims, and only the other resources that its checks need.
- `nodes/proxy`, the one broad read, is granted only while the `volumes` check is on. The kubelet's volume statistics are read through it.
- It writes one ConfigMap, its own, and never touches a Secret.
- It does not use the operator's rights. The operator, for its part, has a Role in its own namespace for the CronJob and the ConfigMap of what it has published. That Role is there whether or not the watchdog is on, so turning the watchdog off leaves the operator able to remove the CronJob.

`scripts/stage-manager-chart-checks.sh` renders the chart and fails when any of this widens.

## How the facts reach Direct

The facts are public events appended to the outbox of an event store through the Production's operator client. The link that the environment's one enrollment sets up between its Chronicle and the operator carries them: the Chronicle dials out, and nothing connects in. The policy of that connection must list the watchdog's event types, or they stay in the outbox.

## Not part of this

The job sends no email or webhook, and it runs no remedies. Whoever reads the facts decides who is told. The checks that need a client library that cannot be compiled natively (`runners`, `agent-harness`), and the ones that need settings of their own, stay with the other watchdog.
