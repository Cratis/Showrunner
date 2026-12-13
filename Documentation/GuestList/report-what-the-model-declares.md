---
title: Report what the model declares
description: Have a product tell its operator, one fact per change, which parts, audiences, blocks, gates, rehearsals and systems it declares and which decisions it recorded, and read both.
---

A product that evaluates availability with the Arc availability engine already knows what its model declares. This page makes it tell the operator, so the operator can show what can be granted, since when, and whether a decision has reached the product. Nothing is polled, nothing ticks and the operator never claims the product is connected: the product reports a change when there is one, and only the change.

## Report from the product

The reporting is part of `Cratis.Showrunner.GuestList.Availability`. Register it as described in [Feed the availability engine](./feed-the-availability-engine.md); it adds `AvailabilityReporter` and a hosted service that runs it when the host starts.

```csharp
builder.Services.AddGuestList(options => options.Product = "ledger");
builder.Services.AddGuestListAvailability(options => options.EnvironmentName = "Production");
```

The reporter works out what the product declares now from:

- `IAvailabilityManifest`: the audiences, availability blocks, gates, context values and personas of the model, and the parts it lists. Register the manifest the model's generated code provides; without one the manifest is empty.
- `DiscoveredParts`: every module, feature, slice, command and query Arc's availability engine found in the application, when the Arc host registered it.
- `IDeclaredRehearsals`: the rehearsals the application declares, with their presets and who they are for.
- `IKnownSystems`: the systems that call the product.
- The engine's `GrantAllDeclaredAudiences` switch.

It compares that with what the product last reported for its environment and appends the difference to the outbox, one fact per change, see [Contracts](./contracts.md#product-events). Something new is declared, something declared differently is changed, and something that is gone is no longer declared. A product whose model declares more audiences after an upgrade therefore reports one `AudienceDeclared` for each new audience, and nothing about the ones it already reported.

- **Read from the outbox.** What was last reported is read from the facts in the product's own outbox, which never lag behind what was appended. A restart, a second instance or a build that declares the same reports nothing again. Declaring the same things in another order is not a change.
- **Never in the way of the host.** Reporting runs in the background. When Chronicle cannot be reached it tries again every `RetryInterval` and the host starts regardless.
- **Idempotent.** The facts of one report are appended together, under a key made from their content and the last fact reported before them, so two instances starting together append them once.
- **Nothing taken back before the model loads.** While the manifest declares nothing and the application declares no rehearsal, which is also how a model reads before it is loaded, what the model declared before is kept as it was reported. Parts and systems are still compared.

| Option of `GuestListOptions` | Default | What it does |
| --- | --- | --- |
| `Environment` | the engine's `EnvironmentName` | The environment the product reports from, told with every fact |
| `OperatorAudience` | **required** | The routing audience of the operator; every report is addressed to it |
| `RetryInterval` | 30 seconds | How long to wait before reporting again after a failure |

When the engine's `GrantAllDeclaredAudiences` switch is turned on, the product reports `EveryDeclaredAudienceGranted`, and `EveryDeclaredAudienceNoLongerGranted` when it is turned off again, so the operator can say that an environment grants everything whatever it decided.

### Report the systems that call the product

An operator grants an audience to one system by its client id, so the operator has to know which systems there are. Tell the product's `IKnownSystems` about them. The default, `InMemoryKnownSystems`, knows none until you give it some; register your own `IKnownSystems` to read them from wherever your product keeps its client registrations:

```csharp
var systems = new InMemoryKnownSystems();
systems.Set([
    new SystemDeclaration("crm-sync", SystemKind.Api, "CRM sync"),
    new SystemDeclaration("reports-assistant", SystemKind.Mcp, "Reports assistant")]);
services.AddSingleton<IKnownSystems>(systems);
```

A system the product did not report before is reported as `SystemDeclared`, one it knows as another kind or by another name as `SystemChanged`, and one it no longer knows as `SystemNoLongerDeclared`. When a client id is given twice, the first counts. The operator reads them as `ProductSystems`.

### Report the rehearsals the application declares

An operator grants and suspends for one rehearsal by its name, and should see what the rehearsal's own preset already grants and suspends. Tell the product's `IDeclaredRehearsals` which rehearsals the application declares to Arc. The default, `InMemoryDeclaredRehearsals`, holds none until you give it some; register your own `IDeclaredRehearsals` to read them from the application's rehearsal declarations:

```csharp
var rehearsals = new InMemoryDeclaredRehearsals();
rehearsals.Set([
    new RehearsalDeclaration("Staging", "Before a release", ["Preview"], ["Billing/Invoicing"])]);
services.AddSingleton<IDeclaredRehearsals>(rehearsals);
```

Say who each rehearsal is for as well, so the operator sees who may select it and who may override availability in it, and can grant those audiences. Give the audiences as availability alternatives, the way the application declares them to Arc; leave out the authorization policy, which stays the application's concern:

```csharp
rehearsals.Set(
    [new RehearsalDeclaration("Staging", "Before a release", ["Preview"], ["Billing/Invoicing"])],
    [new RehearsalAccessDeclaration(
        "Staging",
        Availability: [new AvailabilityAlternative(["Rehearsers"], [])],
        OverridesAvailability: [new AvailabilityAlternative(["Testers"], [])])]);
```

A new rehearsal is reported as `RehearsalDeclared`, with its preset and who it is for; who it is for is empty when the application does not say. After that, the preset and who the rehearsal is for are compared on their own: a changed description or preset is `RehearsalPresetChanged`, a change in who it is for is `RehearsalAccessChanged`, and a rehearsal that is gone is `RehearsalNoLongerDeclared`. Rehearsal names are compared without regard to case. Only what is said about a declared rehearsal counts, and when a rehearsal is given more than once, the last one counts. What it means is in [Who a rehearsal is for](./contracts.md#who-a-rehearsal-is-for).

### Report every part of the application

A product also reports every module, feature, slice, command, query and screen of the application, whether the model declares anything about it or not, because any part can be suspended. Each is one fact of its own kind, such as `ModuleDeclared` or `CommandDeclared`, with its path and its name. A part Arc discovered is a command when it is a model-bound command and a query otherwise; a part the manifest lists is the kind it names. A part the manifest calls only a part, and Arc did not discover, is left out, because its kind cannot be told.

The name is what the path ends with, so a part never changes: one that moves, or becomes another kind of part at the same path, is no longer declared as it was and declared as it is. The operator reads the parts as `ProductParts`, per environment, and picks the part to suspend from the list, see [Grant audiences as an operator](./grant-audiences-as-an-operator.md#suspend-and-resume-a-part).

### Tell the operator which decisions arrived

For every decision the product records, it appends one `AudienceDecisionReceived` with `DecidedAt` set to when the operator decided. It follows what the product recorded, so a decision that is delivered again, or one the product ignored such as one for a tenant it does not have, produces no receipt and stays waiting. This part is in `Cratis.Showrunner.GuestList` itself and needs no availability engine.

## Read it as an operator

The operator's host subscribes to the product's published events, as it does for any product events, and appends them to the event log that the authoring read models read. The wiring belongs to the host. It then has:

| Read model | Built from | Answers |
| --- | --- | --- |
| `ProductAvailability` | the audience, block, gate, context value, persona and rehearsal facts, and `EveryDeclaredAudienceGranted` / `EveryDeclaredAudienceNoLongerGranted` | What the product declares in each environment, and what each fact added, removed or changed |
| `ProductParts` | the part facts | The parts of the product in each environment |
| `ProductSystems` | `SystemDeclared`, `SystemChanged`, `SystemNoLongerDeclared` | The systems that call the product in each environment |
| `AudienceDelivery` | `AudienceDecisionReceived` | For each environment, the newest decision it received |

`ProductAvailability` keeps what each environment declares, ordered by environment name, and a list of changes, oldest first. Each environment holds the rehearsals it declares, with their presets, in `Rehearsals`, and who they are for in `RehearsalAccess`, for the rehearsals that say so. `DeclaredAt` is when the environment last reported a change. A change is one fact: it lists the audience, block, gate, context value, persona or rehearsal it added, removed or declared differently. A rehearsal whose preset or access changed is declared differently. Granting every declared audience is held on the environment and is not a change in the list.

`AudienceDelivery` keeps a high-water mark and not a ledger. Chronicle delivers the decisions of a product in order, so a decision is waiting in an environment when it was taken after `ReceivedThrough`:

```csharp
var waiting = delivery.Environments.Single(_ => _.Environment == "Production").IsWaiting(decision.DecidedAt);
```

An environment that has not received anything is waiting for every decision. That is all the operator knows; it is not a statement that the product is down.

The undeclared grants report uses the product's own declaration for the primary environment, set with `PrimaryEnvironment`, and falls back to `DeclaredAudiences` when the product has not reported.

## When it does not report

| You see | Cause |
| --- | --- |
| `ProductAvailability` is empty for a product | The product has not reported: the model declares nothing, no manifest is registered, or the product is not running a version that reports |
| A decision stays waiting | The product has not recorded it. A tenant the product does not have is ignored and logged by the product |
| A change is not shown | Only a different declaration is a change; the same things in another order are not |
| A part is missing from `ProductParts` | The manifest lists it only as a part and Arc did not discover it, so its kind cannot be told, or its path is not a valid part path |
