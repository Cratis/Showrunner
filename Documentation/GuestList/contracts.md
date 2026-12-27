---
title: GuestList contracts
description: The public events an operator publishes to grant and withdraw an audience, the events a product sends back about declarations and decisions, and schema guards.
---

`Cratis.Showrunner.GuestList.Contracts` holds the events an operator and a product exchange. It has no behavior and depends only on Chronicle. The events are `[Public]` and name no origin store, because they are shared by operator stores whose names vary by deployment; the product subscribes to the operator stores explicitly, see [Receive audiences in a product](./receive-audiences-in-a-product.md).

The operator publishes `AudienceGranted` and `AudienceWithdrawn`. The product publishes back what it declares, one fact per change, and `AudienceDecisionReceived`, see [Product events](#product-events).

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

The product publishes these from its own outbox, under its own name, so all of them share the stream of the product's decisions and arrive in the order they were reported. All types are in `Cratis.Showrunner.GuestList.Contracts.Availability`. Every event is generation 1.

What the product declares is reported as facts, one per change. Every fact starts with `Product` and `Environment: EnvironmentName`; the table lists the fields that follow.

| Event | Fields after `Product` and `Environment` | Identified by |
| --- | --- | --- |
| `ModuleDeclared`, `FeatureDeclared`, `SliceDeclared`, `CommandDeclared`, `QueryDeclared`, `ScreenDeclared` | `Path: PartPath`; `Name` | `Path` |
| `ModuleNoLongerDeclared`, `FeatureNoLongerDeclared`, `SliceNoLongerDeclared`, `CommandNoLongerDeclared`, `QueryNoLongerDeclared`, `ScreenNoLongerDeclared` | `Path: PartPath` | `Path` |
| `AudienceDeclared`, `AudienceChanged` | `Name: AudienceName`; `Description`; `Source` | `Name` |
| `AudienceNoLongerDeclared` | `Name: AudienceName` | `Name` |
| `AvailabilityBlockDeclared`, `AvailabilityBlockChanged` | `Name`; `Description`; `Source`; `Alternatives: AvailabilityAlternative[]` | `Name` |
| `AvailabilityBlockNoLongerDeclared` | `Name` | `Name` |
| `GateDeclared`, `GateChanged` | `Target`; `Alternatives: AvailabilityAlternative[]` | `Target` |
| `GateNoLongerDeclared` | `Target` | `Target` |
| `ContextValueDeclared`, `ContextValueChanged` | `Scope` as a dotted path, empty for the whole application; `Name`; `Type`; `Origin`; `Required` | `Scope` and `Name` |
| `ContextValueNoLongerDeclared` | `Scope`; `Name` | `Scope` and `Name` |
| `PersonaDeclared`, `PersonaChanged` | `Name`; `Audiences: AudienceName[]` | `Name` |
| `PersonaNoLongerDeclared` | `Name` | `Name` |
| `RehearsalDeclared` | `Name: RehearsalName`; `Description`; `Grants: AudienceName[]`; `Suspends: PartPath[]`; `Availability: AvailabilityAlternative[]`; `OverridesAvailability: AvailabilityAlternative[]` | `Name`, without regard to case |
| `RehearsalPresetChanged` | `Name: RehearsalName`; `Description`; `Grants: AudienceName[]`; `Suspends: PartPath[]` | `Name` |
| `RehearsalAccessChanged` | `Name: RehearsalName`; `Availability: AvailabilityAlternative[]`; `OverridesAvailability: AvailabilityAlternative[]` | `Name` |
| `RehearsalNoLongerDeclared` | `Name: RehearsalName` | `Name` |
| `SystemDeclared`, `SystemChanged` | `ClientId: SystemClientId`; `Kind: SystemKind`; `Name` | `ClientId` |
| `SystemNoLongerDeclared` | `ClientId: SystemClientId` | `ClientId` |
| `EveryDeclaredAudienceGranted`, `EveryDeclaredAudienceNoLongerGranted` | none | the environment |

The facts are data about the application and its model, not about who holds what:

- A `Declared` fact says something is new, a `Changed` fact that something already declared is declared differently, and a `NoLongerDeclared` fact that it is gone. Each thing is compared on its own, so a change to one audience is one `AudienceChanged` and says nothing about the others.
- A part's name is what its path ends with, so a part never changes. A part that moves, or that is another kind of part at the same path, is no longer declared as it was and declared as it is. The path is what `PartSuspended` and `PartResumed` address.
- A rehearsal's preset (`Description`, `Grants`, `Suspends`) and who it is for (`Availability`, `OverridesAvailability`) change on their own, as `RehearsalPresetChanged` and `RehearsalAccessChanged`.
- A gate or a block opens when any one of its alternatives does, so the operator needs no expression evaluator. An alternative (`Audiences: AudienceName[]` that must all be held; `Conditions: string[]` that must all hold, as the model wrote them) with no audiences and no conditions always opens.
- Conditions are text. The operator shows them and never evaluates them; the product's own engine is the only evaluator.
- No field is ever null. Text the model does not give is an empty string, and every list is in ordinal order, so declaring the same things in another order is not a change.
- `EveryDeclaredAudienceGranted` says the environment grants every declared audience to everyone, whatever the operator decided, until `EveryDeclaredAudienceNoLongerGranted`. It is the engine's environment switch, which only a local or test environment may turn on.

The product works the facts out from what the application tells it, see [Report what the model declares](./report-what-the-model-declares.md). These types stay in the contracts for that; no event carries them:

| Type | Fields |
| --- | --- |
| `SystemDeclaration` | `ClientId: SystemClientId`; `Kind: SystemKind`; `Name`, empty when the product gives none |
| `RehearsalDeclaration` | `Name: RehearsalName`; `Description`; `Grants: AudienceName[]` the rehearsal's preset grants; `Suspends: PartPath[]` the parts its preset suspends |
| `RehearsalAccessDeclaration` | `Rehearsal: RehearsalName`; `Availability: AvailabilityAlternative[]` who may select the rehearsal; `OverridesAvailability: AvailabilityAlternative[]` who may override availability inside it |

| Event | Fields | Meaning |
| --- | --- | --- |
| `AudienceDecisionReceived` | `Product`; `Environment: EnvironmentName`; `Decision: AudienceDecision`; `Level: AudienceLevel`; `TenantId`; `UserId`; `Audience: AudienceName`; `DecidedAt`; `ClientId: SystemClientId`; `Rehearsal: RehearsalName` | The product recorded an operator decision |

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
| `AudienceDecision` | `Granted = 0`, `Withdrawn = 1` |

## Audience is also a routing label

Chronicle has its own routing option called the audience: a label on a subscription and on an event that decides which subscriber receives it, see [Audience routing](../BoxOffice/audience-routing.md). It is separate from the `Audience` field of these events, which is the name of the audience being granted. GuestList uses the routing audience to address a decision to its product, with the product's name as the label. The field never takes part in routing.

## Systems that call the product

The product publishes `SystemDeclared`, `SystemChanged` and `SystemNoLongerDeclared` to say which systems call it, so an operator can pick one to grant an audience to, see [Product events](#product-events). A system is identified by its client id; one the product knows as another kind or by another name is changed. A product that knows no systems publishes nothing about them. How a product says which systems it knows is in [Report what the model declares](./report-what-the-model-declares.md).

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

The rehearsal was added to events that had shipped, in place, as an additive change. `AudienceGranted`, `AudienceWithdrawn`, `AudienceDecisionReceived`, `PartSuspended` and `PartResumed` gained an optional `Rehearsal`, and `AudienceLevel` and `SuspensionLevel` gained `Rehearsal`. They are still generation 1, with no migration:

- An event stored or published before the change has no rehearsal. It reads with `Rehearsal` as `null`, so it keeps the level it had.
- Code that constructs these events without naming a rehearsal still compiles, because the new parameters come last and default to `null`.
- A product that has not been updated reads a decision at the `Rehearsal` level as a level it does not know. It ignores it as malformed, so it never takes a rehearsal's decision for one about production.

The operator's own facts (`AudienceGrantDecided`, `AudienceWithdrawalDecided`, `PartSuspensionDecided` and `PartResumeDecided` in `GuestList.Authoring`) gained an optional `Rehearsal` in the same way.

In-place evolution needs a Chronicle kernel that accepts additive schema changes, which it does by default.

## Suspensions

The operator publishes `PartSuspended` and `PartResumed`, in the same product-wide stream as the audience decisions. They are generation 1 and have the same fields: `Product`; `Level: SuspensionLevel` (`Tenant = 0`, `User = 1`, `System = 2` or `Rehearsal = 3`); `TenantId`; `UserId`; `Part: PartPath`; `Rehearsal: RehearsalName`, optional. `TenantId`, `UserId` and `Rehearsal` are empty or absent when the level does not name them. The newest decision about the same part at the same level wins, and a path covers everything below it. Resuming ends the suspension of its own level only.

The product reports the parts it has back, one fact per part: `ModuleDeclared`, `FeatureDeclared`, `SliceDeclared`, `CommandDeclared`, `QueryDeclared` or `ScreenDeclared` when it has a part it did not report before, and the matching `NoLongerDeclared` when it no longer has it, see [Product events](#product-events). The path is what `SuspendPart` and `ResumePart` take as `Part`.

## Rehearsals

A rehearsal is a stage inside the production deployment, such as `Staging`, that the application declares to Arc with a preset: audiences every caller in it gets and parts it suspends. A request runs in a rehearsal when Arc resolves one for it from the `x-cratis-rehearsal` header, after Arc's own trust rules.

- The product reports the rehearsals it declares, with their presets, as `RehearsalDeclared` and `RehearsalPresetChanged`, so an operator sees what each rehearsal already grants and suspends.
- An operator grants an audience to, or suspends a part for, one rehearsal at the `Rehearsal` level. That decision applies to every caller of a request in that rehearsal, on top of its preset, and never to production or another rehearsal.
- The rehearsal level names the rehearsal and nothing else: no tenant, user or system.
- Names compare without regard to case. The product records a rehearsal's decisions under the lowercase name, so `Staging` and `staging` are the same rehearsal.
- Update products before deciding at the rehearsal level, because a product that has not been updated does not know it and ignores the decision.

### Who a rehearsal is for

Selecting a rehearsal is gated like a command or a query: availability first, then authorization. The application declares for each rehearsal which audiences make it available, and which policy authorizes it. It can also let callers inside the rehearsal override availability, again for some audiences and under a policy. The product reports the availability part in `RehearsalDeclared` and `RehearsalAccessChanged`, so an operator sees who each rehearsal is selectable by and can grant those audiences:

- `Availability` lists the ways the rehearsal opens for selection: a caller who holds every audience of one alternative, with its conditions, may select it. `OverridesAvailability` does the same for overriding availability inside the rehearsal.
- Audiences count as they do in production: tenant, user and system grants. A rehearsal's own preset and the operator's grants for the rehearsal never make it selectable, so a rehearsal cannot grant access to itself.
- The policy is not reported. It is the application's concern, and a caller that holds the audiences can still be refused by it.
- Only what is said about a declared rehearsal is reported, with the alternatives in a fixed order. A rehearsal whose `Availability` is empty declares no availability for selection: its policy alone decides, and with no policy either nobody may select it outside development. An empty `OverridesAvailability` says the same about overriding.

## Role events

The product also publishes what roles it declares, from the same outbox and under its own name, so these arrive in order with the other facts it reports. All types are in `Cratis.Showrunner.GuestList.Contracts.Roles`. Every event is generation 1 and starts with `Product` and `Environment: EnvironmentName`; the table lists the fields that follow.

| Event | Fields after `Product` and `Environment` | Identified by |
| --- | --- | --- |
| `RoleDeclared`, `RoleChanged` | `Name: RoleName`; `Description`; `Carries: RoleName[]`; `OperatorOnly` | `Name` |
| `RoleNoLongerDeclared` | `Name: RoleName` | `Name` |
| `SystemOwnerRolesChanged` | `Roles: RoleName[]`, the whole set of system owner roles, reported whenever it differs from the last one | The product and environment |
| `OperationRolesDeclared`, `OperationRolesChanged` | `Kind` (`Command` or `Query`); `Name`; `Roles: RoleName[]`; `Policies: string[]`; `Scopes: string[]`; `AllowsAnonymous` | `Kind` and `Name` |
| `OperationRolesNoLongerDeclared` | `Kind`; `Name` | `Kind` and `Name` |

A `Declared` fact says something is new, a `Changed` fact that something already declared is declared differently, and a `NoLongerDeclared` fact that it is gone. Each is compared on its own. Role names are case-sensitive, every list is in ordinal order, no field is ever null, and a role that is not the product's own, such as a role of Cratis Identity, is named in `Carries` like any other. How the product reports them is in [Report the roles a product declares](./report-the-roles-a-product-declares.md).
