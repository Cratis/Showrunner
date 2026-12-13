---
title: Grant audiences as an operator
description: Host the GuestList authoring backend in your own application to grant and withdraw audiences for your products, without Direct.
---

The operator side is the package `Cratis.Showrunner.GuestList.Authoring`. Any Arc application with a Chronicle event store can host it, and Direct is not required.

## Host the authoring backend

1. Reference `Cratis.Showrunner.GuestList.Authoring`.
2. Register the policy that admits who may decide. Every command and query requires `GuestListAuthoring.Policy`, and a host that does not register it cannot use them:

```csharp
builder.Services.AddArcAuthorizationPolicy<OperatorsOnly>(GuestListAuthoring.Policy);
builder.Services.AddGuestListAuthoring();
```

3. Optionally register an `IKnownTenants` that knows the tenants of your products, such as one backed by Box Office. Without it any named tenant is accepted and the product refuses a tenant it does not have.
4. Name your event store in each product's `OperatorStores`, see [Receive audiences in a product](./receive-audiences-in-a-product.md).

| Option | Default | What it does |
| --- | --- | --- |
| `DeclaredAudiences` | empty | For each product, the audiences its application declares; used by the undeclared grants report when the product has not reported its own declaration |
| `PrimaryEnvironment` | `Production` | The environment whose reported declaration counts when a product reports from more than one |

## Commands

| Command | Fields | Does |
| --- | --- | --- |
| `GrantAudience` | `Product`, `Level`, `TenantId`, `UserId`, `Audience`, `ClientId`, `Kind`, `Rehearsal` | Grants an audience at a level |
| `WithdrawAudience` | `Product`, `Level`, `TenantId`, `UserId`, `Audience`, `ClientId`, `Kind`, `Rehearsal` | Withdraws it from that level only |
| `SuspendPart` | `Product`, `Level`, `TenantId`, `UserId`, `Part`, `Rehearsal` | Suspends a part for a tenant, a user, the system or one rehearsal |
| `ResumePart` | `Product`, `Level`, `TenantId`, `UserId`, `Part`, `Rehearsal` | Ends the suspension of that level only |

Each level names exactly what it needs: a tenant decision a tenant and no user, a user decision a tenant and a user, a system decision neither, a named-system decision (`NamedSystem`) a client id and a kind (`Mcp`, `Api` or `Other`) and no tenant or user, and a rehearsal decision (`Rehearsal`) a rehearsal name and nothing else. `ClientId`, `Kind` and `Rehearsal` are optional for the other levels, so a caller written before named systems or rehearsals keeps working. Anything else is refused with a validation message, as are an empty product, an invalid audience name and a tenant the `IKnownTenants` does not know. Granting an audience that is held, or withdrawing one that is not, succeeds and records nothing, so a retried command is harmless.

```csharp
await commands.Execute(new GrantAudience("ledger", AudienceLevel.User, "acme", "alice", "Plus"));
```

### Grant to one system

`System` grants an audience to every system that calls the product. To grant one to a single system, use `NamedSystem` with the system's client id and kind:

```csharp
await commands.Execute(new GrantAudience("ledger", AudienceLevel.NamedSystem, TenantId.NotSet, UserId.NotSet, "Plus", "crm-sync", SystemKind.Mcp));
```

A system is who its client id says it is, so granting again with another kind records nothing. Withdrawing from a named system removes that system's grant only; the grants of `System` and of other named systems stay. The client ids a product knows are in the `ProductSystems` query, see [Systems that call a product](#systems-that-call-a-product).

### Grant to one rehearsal

`Rehearsal` grants an audience to every caller while a request runs in one rehearsal, on top of the rehearsal's preset. Name the rehearsal as the product declares it; case does not matter:

```csharp
await commands.Execute(new GrantAudience("ledger", AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, "Preview", Rehearsal: "Staging"));
```

A rehearsal name starts with a letter and holds letters, digits and hyphens, up to 32 characters, and is never `Production` or `Main`; anything else is refused. The rehearsals a product declares, with their presets, are in the `ProductAvailability` query, see [Report what the model declares](./report-what-the-model-declares.md#read-it-as-an-operator). A grant to a rehearsal the product does not declare is kept, but no request ever runs in it.

## Queries

| Read model | Query | Returns |
| --- | --- | --- |
| `ProductGuestList` | `ForProduct(product)` | every grant held for the product, observable |
| `ProductParts` | `ForProduct(product)` | every part of the application the product has in each environment, as it reported them, to pick a part to suspend from, observable |
| `ProductSuspensions` | `ForProduct(product)` | the parts suspended now and the history of every suspension and resume, observable |
| `UndeclaredAudienceGrant` | `ForProduct(product)` | the grants whose audience the product does not declare, observable; empty when no audiences are declared for the product. What the product reported for the primary environment beats `DeclaredAudiences`, which stays as the fallback for a product that has not reported |
| `ProductAvailability` | `ForProduct(product)` | what the product declares in each environment it reports from, and what each fact it reported changed, observable |
| `ProductSystems` | `ForProduct(product)` | the systems the product says call it, in each environment it reports from, with their client id, kind and name, observable |
| `AudienceDelivery` | `ForProduct(product)` | for each environment, the newest decision the product told the operator it recorded, observable |

The last three are built from what the product reports, see [Report what the model declares](./report-what-the-model-declares.md). Until a product reports, they hold nothing about it, and nothing is claimed.

### Systems that call a product

`ProductSystems` lists the client ids an operator can pick from when granting to one system. A product reports them as `SystemDeclared`, `SystemChanged` and `SystemNoLongerDeclared`, one fact per change, see [Report what the model declares](./report-what-the-model-declares.md#report-the-systems-that-call-the-product). A grant to a client id the product does not list is kept: the list says who can be picked, not who holds what. `ProductGuestList` and `UndeclaredAudienceGrant` carry `ClientId` and `Kind` for named-system grants.

## Suspend and resume a part

Audiences are granted and withdrawn; parts are suspended and resumed. `Part` is a path as the declaration report lists it, for example `Fleet/DataQuality` for a feature, and it covers everything below it. `Level` is `Tenant`, `User`, `System` or `Rehearsal`, and names its tenant, user and rehearsal as an audience decision does; a named system has no suspension level. A suspension wins over every audience. Suspending a part already suspended at that level, and resuming one that is not, record nothing, and a resume ends the suspension of its own level only.

```csharp
await commands.Execute(new SuspendPart("ledger", SuspensionLevel.Tenant, "acme", UserId.NotSet, "Fleet/DataQuality"));
await commands.Execute(new ResumePart("ledger", SuspensionLevel.Tenant, "acme", UserId.NotSet, "Fleet/DataQuality"));
await commands.Execute(new SuspendPart("ledger", SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, "Billing", "Staging"));
```

The commands record `PartSuspensionDecided` and `PartResumeDecided`, which the same outbox publishes as `PartSuspended` and `PartResumed`, see [Contracts](./contracts.md#suspensions).

## What is published

The commands record `AudienceGrantDecided` and `AudienceWithdrawalDecided` in the stream of the product. One reactor, `GuestListOutbox`, publishes each as the matching public event, see [Contracts](./contracts.md), keeping the time the operator decided and appending with an idempotency key so a redelivery or a replay publishes nothing twice. Nothing in the authoring side calls Direct or any other service.
