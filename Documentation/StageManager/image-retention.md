---
title: Keep the images of the nodes down with image retention
description: Turn on image retention in the Stage Manager operator's chart and every node keeps only the newest versions of the images of the Performances it runs, so a release does not tip a node into disk pressure.
---

Container images pile up on the nodes that run Performances. Each release pulls the new images and leaves the old ones, and the kubelet removes unused images only when the node's image disk passes 85%. A node therefore sits near that line, and a release that pulls the images of a whole application tips it into disk pressure: the kubelet evicts pods, and new pods wait for room.

Image retention keeps the newest versions of the images of every Performance on each node and removes the older ones. You say how many versions to keep. The default is 2, the current version and the previous one, which is what a rollback needs.

## Turn it on

It is off unless the chart enables it, because it needs the node's container runtime socket (see [what it is allowed to do](#what-it-is-allowed-to-do)).

```yaml
imageRetention:
  enabled: true
  keep: 2
  interval: 10m
```

With Pulumi, pass `ImageRetention` to `StageManagerOperatorArgs`. Passing it is asking for it:

```csharp
var stageManager = new StageManagerOperator("stage-manager", new StageManagerOperatorArgs
{
    Version = version,
    ImageRetention = new StageManagerImageRetentionArgs { Keep = 2 }
});
```

Turn on `dryRun` first to see the plan. The job then logs `would remove ...` for every image and removes nothing.

## Choose how many versions a Performance keeps

The chart's `imageRetention.keep` is the default for the cluster. A Performance that needs more says so:

```yaml
spec:
  imageRetention: 3
```

In Pulumi it is `ImageRetention = 3` in the arguments of the Performance. The operator writes it on the Deployment it renders as the annotation `showrunner.cratis.io/image-retention`, and the job reads it from there. A value below 1 is ignored and the default applies.

## What counts as a version

A version is what a revision of the Deployment runs: the set of its images. The newest versions are kept, as many as the retention says. A revision that only changed the configuration, and runs the same images as the one before it, counts with it, so a configuration change does not push the previous version out.

The job removes an image only when all of these hold:

- A Deployment of a Performance runs, or has run, a version of the same repository.
- It is not one of the newest versions of any such Deployment.
- No container on the node uses it, whatever the history says.

Images of other repositories (the system images, the network plugin, other tenants) are never touched. If one repository is shared with a workload that is not a Performance, that workload's older versions on the node are candidates too, unless a container on the node runs them.

## How it works

A DaemonSet runs the image of the watchdog job with the argument `image-retention` on each node it may be scheduled on. On every interval the job on a node:

1. Reads the Deployments and ReplicaSets that carry the Performance label, and the pods on its node.
2. Lists the images on the node through the container runtime's image service.
3. Works out which images to keep, and removes the others by image id.

A pass that cannot read everything it needs removes nothing and tries again at the next interval. So does a cluster in which the operator runs no workload with a history. The log says what was removed and how many bytes it freed:

```text
removed sha256:9f3c... (412300000 bytes): not one of the newest versions of a workload, and no container on the node uses it (ghcr.io/acme/app:1.4.0)
pass finished: removed 3, failed 0, freed 1190400000 bytes
```

## What it is allowed to do

The job runs as its own service account, which can only list Deployments, ReplicaSets and Pods. It cannot change the cluster.

It also mounts the container runtime's socket from the node (`/run/containerd/containerd.sock` by default, `imageRetention.runtimeSocket` to change it) and runs as root to be allowed to use it. That socket can start containers as root on the node, so mounting it is as powerful as the node itself. That is why image retention is off by default. Everything else about the pod is closed: no capabilities, a read-only root file system, no privilege escalation, no host network and no host process namespace.

If your cluster does not allow that mount, leave it off. The kubelet's own garbage collection keeps working.

## Values

| Value | Default | What it does | Pulumi argument |
| --- | --- | --- | --- |
| `imageRetention.enabled` | `false` | Installs the DaemonSet. Passing the Pulumi arguments turns it on | `ImageRetention.Enabled` |
| `imageRetention.keep` | `2` | How many versions of a Performance's images to keep | `ImageRetention.Keep` |
| `imageRetention.interval` | `10m` | How often each node is looked at: whole minutes (`10m`) or whole hours (`1h`) | `ImageRetention.Interval` |
| `imageRetention.dryRun` | `false` | Logs what would be removed and removes nothing | `ImageRetention.DryRun` |
| `imageRetention.runtimeSocket` | `/run/containerd/containerd.sock` | The socket of the container runtime on the node. CRI-O's is `/var/run/crio/crio.sock` | `ImageRetention.RuntimeSocket` |
| `imageRetention.image.repository`, `.tag` | the watchdog job image, the chart's version | The image of the job | `WatchdogJobImageRepository`, `Version` |
| `imageRetention.resourceName` | `showrunner-image-retention` | The name of the DaemonSet and its service account | `Values` |
| `imageRetention.nodeSelector`, `.tolerations`, `.priorityClassName` | `{}`, `[]`, empty | Where it runs. A node tainted so that no Performance runs there needs nothing | `Values` |
| `imageRetention.resources` | 10m CPU and 32Mi memory requested, 128Mi memory limit | Resources of the pod | `Values` |

## What it does not do

- It does not remove tags from a registry. That saves registry storage, not node disk.
- It does not change the kubelet's own thresholds.
- It does not report metrics yet. What it removed is in the log of each pod, which the cluster's log collector already reads.
