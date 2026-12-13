---
title: GuestList contracts
description: The public events an operator publishes to grant and withdraw an audience, the events a product sends back about declarations and decisions, and schema guards.
---

`Cratis.Showrunner.GuestList.Contracts` holds the events an operator and a product exchange. It has no behavior and depends only on Chronicle. The events are `[Public]` and name no origin store, because they are shared by operator stores whose names vary by deployment; the product subscribes to the operator stores explicitly, see [Receive audiences in a product](./receive-audiences-in-a-product.md).

The operator publishes `AudienceGranted` and `AudienceWithdrawn`. The product publishes `AvailabilityDeclared` and `AudienceDecisionReceived` back, see [Product events](#product-events).

## Events

All types are in `Cratis.Showrunner.GuestList.Contracts.Audiences`.

| Event | Fields | Meaning |
| --- | --- | --- |
| `AudienceGranted` | `Product`; `Level: AudienceLevel`; `TenantId`; `UserId`; `Audience: AudienceName`; `ClientId: SystemClientId`; `Kind: SystemKind`; `Rehearsal: RehearsalName` | An operator grants an audience at a level |
| `AudienceWithdrawn` | `Product`; `Level: AudienceLevel`; `TenantId`; `UserId`; `Audience: AudienceName`; `ClientId: SystemClientId`; `Kind: SystemKind`; `Rehearsal: RehearsalName` | An operator withdraws an audience from a level |

Which of `TenantId`, `UserId`, `ClientId`, `Kind` and `Rehearsal` are filled depends on the level. The others are empty (`Kind` is `None`), except `Rehearsal`, which is optional and left out unless the level is `Rehearsal`. A decision about production therefore has the same shape as one published before rehearsals existed, and an empty `Rehearsal` means the same as none.

| `Level` | Value | `TenantId` | `UserId` | `ClientId` | `Kind` | `Rehearsal` |
| --- | --- | --- | --- | --- | --- | --- |
| `Tenant` | 0 | the tenant | empty | empty | `None` | none |
| `User` | 1 | the user's tenant | the user | empty | `None` | none |
| `System` | 2 | empty | empty | empty | `None` | none |
| `NamedSystem` | 3 | empty | empty | the system's client id | `Mcp`, `Api` or `Other` | none |
| `Rehearsal` | 4 | empty | empty | empty | `None` | the rehearsal |

`System` is every system that calls the product, and means what it always meant. `NamedSystem` is one system, identified by its client id; `Kind` describes it and is not part of who it is. `Rehearsal` is every caller while a request runs in one rehearsal, see [Rehearsals](#rehearsals).

The meaning is the same for both events:

- A grant or a withdrawal affects its own level only. Withdrawing `Plus` from a user leaves the tenant's and the system's grants of `Plus` in place. Withdrawing it from one named system leaves every system's grant and every other named system's grant in place, and withdrawing it from `System` leaves the named systems' grants in place.
- A request made by a named system has the audiences granted to `System` plus its own, never another system's and never a person's.
- The newest decision about the same audience at the same level wins, judged by when the operator decided, not by when the event arrived. An older grant that arrives after a newer withdrawal does not bring the audience back.
- A decision that arrives twice is recorded once.
- An audience name the product does not declare is kept like any other. It never matches a gate and shows up in the undeclared grants report.

The events carry no event source of their own. The operator appends them under the product's name, so all decisions of a product share one stream and arrive in the order they were taken.

## Product events

The product publishes these from its own outbox, under its own name, so all of them share the stream of the product's decisions. All types are in `Cratis.Showrunner.GuestList.Contracts.Availability`. Both events are generation 1.

| Event | Fields | Meaning |
| --- | --- | --- |
| `AvailabilityDeclared` | `Product`; `Environment: EnvironmentName`; `Version: ModelVersion`; `Origin`; `EveryDeclaredAudienceGranted`; `Audiences: AudienceDeclaration[]`; `Availabilities: AvailabilityBlockDeclaration[]`; `Gates: GateDeclaration[]`; `ContextValues: ContextValueDeclaration[]`; `Personas: PersonaDeclaration[]`; `Rehearsals: RehearsalDeclaration[]`; `RehearsalAccess: RehearsalAccessDeclaration[]` | What the product's model declares, reported once per change |
| `AudienceDecisionReceived` | `Product`; `Environment: EnvironmentName`; `Decision: AudienceDecision`; `Level: AudienceLevel`; `TenantId`; `UserId`; `Audience: AudienceName`; `DecidedAt`; `ClientId: SystemClientId`; `Rehearsal: RehearsalName` | The product recorded an operator decision |

`AvailabilityDeclared` is data about the model, not about who holds what. Its parts:

| Type | Fields |
| --- | --- |
| `AudienceDeclaration` | `Name: AudienceName`; `Description`; `Source` |
| `AvailabilityBlockDeclaration` | `Name`; `Description`; `Source`; `Alternatives: AvailabilityAlternative[]` |
| `GateDeclaration` | `Target`; `Alternatives: AvailabilityAlternative[]` |
| `AvailabilityAlternative` | `Audiences: AudienceName[]` that must all be held; `Conditions: string[]` that must all hold, as the model wrote them |
| `ContextValueDeclaration` | `Name`; `Type`; `Origin`; `Scope` as a dotted path, empty for the whole application; `Required` |
| `PersonaDeclaration` | `Name`; `Audiences: AudienceName[]` |
| `RehearsalDeclaration` | `Name: RehearsalName`; `Description`; `Grants: AudienceName[]` the rehearsal's preset grants; `Suspends: PartPath[]` the parts its preset suspends |
| `RehearsalAccessDeclaration` | `Rehearsal: RehearsalName`; `Availability: AvailabilityAlternative[]` who may select the rehearsal; `OverridesAvailability: AvailabilityAlternative[]` who may override availability inside it |

- A gate or a block opens when any one of its alternatives does, so the operator needs no expression evaluator. An alternative with no audiences and no conditions always opens.
- Conditions are text. The operator shows them and never evaluates them; the product's own engine is the only evaluator.
- Text the model does not give is an empty string, never null. `Rehearsals` is optional: a declaration reported before rehearsals existed has none, which means the product declares no rehearsals. `RehearsalAccess` is optional too, see [Who a rehearsal is for](#who-a-rehearsal-is-for). Declarations are in a fixed order, so declaring the same things in another order is not a change.
- `Version` is the product build's informational version. It is not part of what is compared, so a new build that declares the same is not reported again.
- `EveryDeclaredAudienceGranted` is true when the environment grants every declared audience to everyone, whatever the operator decided. It is the engine's environment switch, which only a local or test environment may turn on.

`AudienceDecisionReceived` is the one fact the operator cannot know for itself:

- It is published once per decision the product recorded. A decision that is delivered again produces none, and neither does one the product ignored, for instance for a tenant it does not have, so that decision stays waiting.
- `DecidedAt` is the operator decision's own occurred time. It is the only way to pair a receipt with the decision it answers.
- `Decision` is `Granted = 0` or `Withdrawn = 1`. The `Level`, `TenantId`, `UserId`, `ClientId` and `Rehearsal` follow the same table as above. The rehearsal is in lowercase, the form the product records it under.
- It is not a heartbeat. Nothing is published while nothing is decided, and no event says the product is connected.

How the product reports them is in [Report what the model declares](./report-what-the-model-declares.md).

## Shared types

| Type | Shape |
| --- | --- |
| `Product` | Text; the product the decision is for |
| `TenantId` | Text; the name of the tenant's Chronicle namespace in the product |
| `UserId` | Text; the user as the product's identity provider names them |
| `AudienceName` | Text; starts with a letter, then letters, digits and underscores, up to 64 characters, case-sensitive |
| `AudienceLevel` | `Tenant = 0`, `User = 1`, `System = 2`, `NamedSystem = 3`, `Rehearsal = 4` |
| `RehearsalName` | Text; starts with a letter, then letters, digits and hyphens, up to 32 characters, never `Production` or `Main`, compared without regard to case; none unless the level is `Rehearsal` |
| `SystemClientId` | Text; the client id a system authenticates with, up to 256 characters; empty unless the level is `NamedSystem` |
| `SystemKind` | `None = 0`, `Mcp = 1`, `Api = 2`, `Other = 3`; `None` unless the level is `NamedSystem` |
| `EnvironmentName` | Text; the environment the product reports from, such as `Production`; empty when the product does not name it |
| `ModelVersion` | Text; the product build's informational version |
| `AudienceDecision` | `Granted = 0`, `Withdrawn = 1` |

## Audience is also a routing label

Chronicle has its own routing option called the audience: a label on a subscription and on an event that decides which subscriber receives it, see [Audience routing](../BoxOffice/audience-routing.md). It is separate from the `Audience` field of these events, which is the name of the audience being granted. GuestList uses the routing audience to address a decision to its product, with the product's name as the label. The field never takes part in routing.

## Systems that call the product

The product publishes `SystemsDeclared` to say which systems call it, so an operator can pick one to grant an audience to. It is generation 1 and additive, in `Cratis.Showrunner.GuestList.Contracts.Availability`.

| Event | Fields | Meaning |
| --- | --- | --- |
| `SystemsDeclared` | `Product`; `Environment: EnvironmentName`; `Systems: SystemDeclaration[]` | The whole list of systems the product knows in one environment, reported once per change |

| Type | Fields |
| --- | --- |
| `SystemDeclaration` | `ClientId: SystemClientId`; `Kind: SystemKind`; `Name`, empty when the product gives none |

Each report replaces the earlier list of its environment, ordered by client id. A product that has never reported and knows no systems publishes nothing. How a product says which systems it knows is in [Report what the model declares](./report-what-the-model-declares.md).

## Released generations

`EventSchemas.snapshot.json` records the schema of every event. A specification compares the code with it, so a changed schema fails the build until the snapshot is regenerated on purpose:

```shell
GUESTLIST_UPDATE_EVENT_SCHEMA_SNAPSHOT=1 dotnet test Source/DotNET/GuestList.Contracts/GuestList.Contracts.csproj
```

`ReleasedEventSchemas.json` lists the generations that have shipped. A listed generation must stay in the snapshot and in code. Its schema may only change in a way Chronicle evolves in place, which the specification checks with Chronicle's own classification:

- adding a property that is optional or nullable, such as a trailing record parameter with a `null` default;
- adding a member to an enumeration.

The snapshot then records the new schema under the same generation. Any other change, such as a new required property or a changed or removed one, needs a new generation and a migration.

An event store that the kernel's operator lists in `strictEventTypeSchemaEventStores` refuses in-place evolution, so a product that runs in such a store cannot register the evolved events.

### Naming a system

`AudienceGranted`, `AudienceWithdrawn` and `AudienceDecisionReceived` carry a client id (and, for the first two, a kind) so an audience can be granted to one named system. They have one generation, the latest, and no migration: there is no earlier shape to read. An `AudienceLevel.System` grant names no system and means the product-wide system holder, and `AudienceLevel.NamedSystem` is the only level that names one.

Update products before granting an audience to a named system, because a product that has not been updated does not know the level.

### Naming a rehearsal

The rehearsal was added to events that had shipped, in place, as an additive change. `AudienceGranted`, `AudienceWithdrawn`, `AudienceDecisionReceived`, `PartSuspended` and `PartResumed` gained an optional `Rehearsal`, `AvailabilityDeclared` gained an optional `Rehearsals`, and `AudienceLevel` and `SuspensionLevel` gained `Rehearsal`. They are still generation 1, with no migration:

- An event stored or published before the change has no rehearsal. It reads with `Rehearsal` or `Rehearsals` as `null`, so it keeps the level it had, and a declaration without rehearsals declares none.
- `AvailabilityDeclared` later gained an optional `RehearsalAccess` in the same way. A declaration reported before it reads with `RehearsalAccess` as `null`: no rehearsal says who it is for.
- Code that constructs these events without naming a rehearsal still compiles, because the new parameters come last and default to `null`.
- A product that has not been updated reads a decision at the `Rehearsal` level as a level it does not know. It ignores it as malformed, so it never takes a rehearsal's decision for one about production.

The operator's own facts (`AudienceGrantDecided`, `AudienceWithdrawalDecided`, `PartSuspensionDecided` and `PartResumeDecided` in `GuestList.Authoring`) gained an optional `Rehearsal` in the same way.

In-place evolution needs a Chronicle kernel that accepts additive schema changes, which it does by default. Chronicle evolves a generation in place only when properties are added to the event itself, not to the items of a list it holds. That is why who a rehearsal is for is a list of its own, `RehearsalAccess`, keyed by the rehearsal, rather than more fields on `RehearsalDeclaration`.

## Suspensions

The operator publishes `PartSuspended` and `PartResumed`, in the same product-wide stream as the audience decisions. They are generation 1 and have the same fields: `Product`; `Level: SuspensionLevel` (`Tenant = 0`, `User = 1`, `System = 2` or `Rehearsal = 3`); `TenantId`; `UserId`; `Part: PartPath`; `Rehearsal: RehearsalName`, optional. `TenantId`, `UserId` and `Rehearsal` are empty or absent when the level does not name them. The newest decision about the same part at the same level wins, and a path covers everything below it. Resuming ends the suspension of its own level only.

The product publishes `PartsDeclared` back, generation 1: `Product`; `Environment: EnvironmentName`; `Parts: PartDeclaration[]`, each with `Kind` (`module`, `feature`, `slice`, `command`, `query` or `screen`), `Path: PartPath` and `Name`. It is the whole list of the parts the application has, and the newest report of an environment replaces the one before. The path is what `SuspendPart` and `ResumePart` take as `Part`.

## Rehearsals

A rehearsal is a stage inside the production deployment, such as `Staging`, that the application declares to Arc with a preset: audiences every caller in it gets and parts it suspends. A request runs in a rehearsal when Arc resolves one for it from the `x-cratis-rehearsal` header, after Arc's own trust rules.

- The product reports the rehearsals it declares, with their presets, in `AvailabilityDeclared.Rehearsals`, so an operator sees what each rehearsal already grants and suspends.
- An operator grants an audience to, or suspends a part for, one rehearsal at the `Rehearsal` level. That decision applies to every caller of a request in that rehearsal, on top of its preset, and never to production or another rehearsal.
- The rehearsal level names the rehearsal and nothing else: no tenant, user or system.
- Names compare without regard to case. The product records a rehearsal's decisions under the lowercase name, so `Staging` and `staging` are the same rehearsal.
- Update products before deciding at the rehearsal level, because a product that has not been updated does not know it and ignores the decision.

### Who a rehearsal is for

Selecting a rehearsal is gated like a command or a query: availability first, then authorization. The application declares for each rehearsal which audiences make it available, and which policy authorizes it. It can also let callers inside the rehearsal override availability, again for some audiences and under a policy. The product reports the availability part in `AvailabilityDeclared.RehearsalAccess`, so an operator sees who each rehearsal is selectable by and can grant those audiences:

- `Availability` lists the ways the rehearsal opens for selection: a caller who holds every audience of one alternative, with its conditions, may select it. `OverridesAvailability` does the same for overriding availability inside the rehearsal.
- Audiences count as they do in production: tenant, user and system grants. A rehearsal's own preset and the operator's grants for the rehearsal never make it selectable, so a rehearsal cannot grant access to itself.
- The policy is not reported. It is the application's concern, and a caller that holds the audiences can still be refused by it.
- Only declared rehearsals that say who they are for are listed, under their declared names, in the order of their names, with their alternatives in a fixed order. A rehearsal that is not listed declares no availability: its policy alone decides, and with no policy either nobody may select it outside development.
- `RehearsalAccess` is `null` when no rehearsal says who it is for, the same as a declaration reported before it existed.
