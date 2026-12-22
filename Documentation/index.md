---
title: Showrunner
description: Equip Cratis applications with Showrunner packages for support, licensing, announcements, feedback and email, plus a Kubernetes deployment operator.
---

Showrunner is a set of ready-made product parts for applications built on [Cratis](https://www.cratis.io): support, licensing, announcements, feedback and email, plus the Kubernetes operator that runs an application.

Without Showrunner, every product that needs a way to report problems, license a tenant, announce a maintenance window, collect feedback or send an invitation builds that machinery again. With Showrunner you add a package, call one registration method and drop in the component: the part brings its own commands, queries, events and screens, and records everything as facts in your application's own Chronicle event store.

## How the parts fit

Each part is a set of packages built as Arc and Chronicle vertical slices:

- **A backend package** you add to your Arc host. It registers its commands, queries, reactors and events; there is nothing else to wire.
- **A contracts package** with the public events the part exchanges with another application, such as the operator of a managed product or the people building your application. Both sides reference it, so neither depends on the other's internals.
- **Generated TypeScript proxies** for the part's commands and queries, with no UI framework dependency.
- **React components** built on `@cratis/arc.react` and `@cratis/components`, for the parts that have a user interface.

The library parts record what they decide as events in your application's own event store, so you can read it with a projection, react to it with a reactor and inspect it with the Chronicle tools you already use. Stage Manager is the exception: it is a service you install in a cluster, not a library you host.

## Start here

1. Pick the part that removes the work you would otherwise build from the table below.
2. Open its overview, which lists the packages and links to the page that adds it to an application.
3. Follow that page to add the part to your application.

Where a part exchanges public events with another application, its contracts page names the events and who publishes them.

## Parts

| Part | What it does |
| --- | --- |
| [Usher](./Usher/index.md) | Support: issue reporting and support conversations between an application's users and the people running it |
| [Box Office](./BoxOffice/index.md) | Licensing: trials, seats, modules, compute allowances and suspension of a managed product's tenants |
| [Marquee](./Marquee/index.md) | Announcements: what the people running a product tell the people using it, with an audience, a display and an exact active window |
| [Cue](./Cue/index.md) | Guided tours: scripted, narrated walkthroughs with a configurable text-to-speech voice-over, and a record of who has taken which tour |
| [Playbill](./Playbill/index.md) | Release notes: captured from the pull request that ships a release, embedded in the build, served from `/.cratis/playbill`, and shown by styleable components that remember what each person has seen |
| [GuestList](./GuestList/index.md) | Audiences: which audiences a tenant, a user or the system is in, granted by the operator and recorded once by the product |
| [Notes](./Notes/index.md) | Feedback: product feedback from an application's users, tied to the slice, screen or component they were looking at, delivered as events to the people building the application |
| [Payments](./Payments/index.md) | Payments: a provider-neutral contract for customers, first and recurring payments, subscriptions and refunds, with Mollie first and one webhook |
| [Herald](./Herald/index.md) | Email: templated, email-safe messages with images, sent over SMTP, retried when the server fails and recorded as facts |
| [Control room](./ControlRoom/index.md) | Operating environments: a control plane that environments connect to outward, with enrollment, liveness and an audited restart, and the screens to run it |
| [Operations](./Operations/index.md) | The watchdog: checks a Kubernetes deployment, confirms what it finds and delivers alerts to Discord, email, Healthchecks and Cratis Direct |
| [Stage Manager](./StageManager/index.md) | The Kubernetes operator: runs an application, or a published Stage application, with its AuthProxy and its own Ante from a Cratis environment, behind one public entry point; runs Chronicle and backs it up |

## When Showrunner is the wrong fit

A part is opinionated: it records its own events and shows its own screens. If your product needs a support, licensing or feedback model that differs from the part's, build your own slice on Arc and Chronicle instead of bending the part. Showrunner parts use Cratis conventions throughout, so they do not suit an application that does not use Arc and Chronicle.
