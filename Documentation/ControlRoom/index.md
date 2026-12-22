---
title: Control room
description: Operate environments from one place over a tunnel each environment opens outward, with enrollment, a certificate authority, liveness, an audited restart and ready-made React screens.
---

The control room lets the people who run products see whether each environment is running and ask it to do a small, named set of things, without opening anything in the environment. An environment connects **out** to a control plane and keeps one mutually authenticated connection open. The control plane sends typed requests down it, and each request carries a grant signed for exactly that request.

Showrunner owns all of it. A host that wants to operate environments, such as Cratis Direct, adds one package, mounts a host and shows the packaged screens. Anyone can build an operator on the same parts, and the tunnel can serve other uses.

## The two ends

| End | What it is | Where |
| --- | --- | --- |
| The environment | Stage Manager's `ControlRoom` resource redeems a code once, keeps its certificate, renews it and answers `status` and `restart-deployment` | [Connect to a control plane](../StageManager/control-room.md) |
| The control plane | A certificate authority, enrollments, environments, liveness and the restart action, as Chronicle events, read models and Arc commands and queries | [Host a control plane](./host-a-control-plane.md) |

## Packages

| Package | What it is |
| --- | --- |
| `Cratis.Showrunner.ControlRoom` | The protocol, grants, enrollment code and bundle, and the environment's enrollment client |
| `Cratis.Showrunner.ControlRoom.Host` | The tunnel endpoint, sessions and enrollment endpoints, over interfaces a host implements |
| `Cratis.Showrunner.ControlRoom.Plane` | The control plane as a product part: authority custody, enrollments and environments as events and read models, commands and queries |
| `@cratis/showrunner.controlroom` | Generated TypeScript proxies for the control plane's commands and queries |
| `@cratis/showrunner.controlroom.react` | The environments screen, the enrollment, revoke and restart dialogs, themable through the `--cratis-*` tokens |

## What is recorded

Facts are events in the host's event store, keyed by the environment: an enrollment was made (only a hash of its secret), it was redeemed, a certificate was issued, the environment was revoked, a restart was requested and what came of it. Whether an environment is connected right now is an observation of the tunnel and is never an event.
