---
title: Audience routing
description: Every event that products and operators publish to each other is addressed, so several products on one operator store each receive only what is meant for them
---

A Chronicle event store's outbox is a broadcast: every store that subscribes to it receives every event of the types it asks for. One operator runs several products, and a product can have several operators, so each would otherwise receive the decisions meant for the others. An **audience** is a tag on an outbox event, named `audience`, that a subscription filters on. The mechanism is Chronicle's: `EventTags.Audience(...)` addresses an append, and `ForAudience(...)` on a subscription filters on it.

Audience routing is required everywhere. Every Showrunner contract event that crosses between an operator and a product is marked `[Audience]`, so Chronicle refuses to append one without an audience (`MissingAudience`), and every subscription to another store filters on the receiver's own audience. A part whose audience options are not set refuses to start, with a message that names the option.

## Which channels are addressed

| Channel | Direction | Addressing |
| --- | --- | --- |
| Tenant registration (`TenantRegistered`, `TenantProvisioned`, `TenantNotProvisioned`) | operator to product and back | The operator addresses the product's audience; the product answers to `OperatorAudience`. |
| Operator decisions (`TrialOpened`, `SeatCapacitySet`, `ModuleGranted`, `TenantSuspended`, ...) | operator to every product | Product subscribes for its own audience: `BoxOfficeOptions.ProductAudience`. The operator addresses what it publishes. |
| Catalog (`OfferPublished`, `OfferWithdrawn`) | operator to a product | Addressed to `CatalogOptions.ProductAudience`. |
| Offering, default offering, started tenants (`OfferingDeclared`, `DefaultOfferingDeclared`, `TenantStartedOnOffer`) | product to operator | Addressed to the operator: `OperatorAudience`. |
| Seat reports (`SeatTaken`, `SeatReleased`, `SeatHolderActive`) and compute reports (`AllowanceExhausted`, `ComputeDayClosed`, `ComputeDayCorrected`) | product to operator | Addressed to the operator: `OperatorAudience`. |
| Support desk traffic (Usher) | both | `UsherOptions.Audience` filters; `UsherOptions.DeskAudience` addresses. |
| Notes published to a collector | application to collector | `NotesOptions.CollectorAudience` addresses; `NoteCollectingOptions.Audience` filters. `NotesOptions.Audience` filters what comes back and names the sender. |
| Collector replies to a note | collector to application | Addressed automatically to the application that named itself with `NotesOptions.Audience`. |
| Marquee announcements | authoring to a product | Addressed to the product (the value of `Product`); `MarqueeOptions.Product` filters. |
| GuestList audience grants | operator to a product | Addressed to the product (the value of `Product`); `GuestListOptions.Product` filters. The routing audience is separate from the `Audience` field of the events. Reports back go to `GuestListOptions.OperatorAudience`. |

## Box Office

```csharp
builder.AddBoxOffice(boxOffice =>
{
    boxOffice.OperatorStores = ["Direct"];
    boxOffice.ProductAudience = "studio";   // receive only what the operator addresses to "studio"
    boxOffice.OperatorAudience = "direct";  // address every report to the operator "direct"
});
```

| Option | Default | Meaning |
| --- | --- | --- |
| `ProductAudience` | **required** | The audience that identifies this product. The subscription to each operator store carries `audience=<value>`, so the operator's events for other products never reach this product's inbox. |
| `OperatorAudience` | **required** | The audience of the operator the product reports to. Everything the product appends to its outbox for the operator is tagged with it. It also sets `OfferingOptions.OperatorAudience`, which is what the offering declaration, the default offering, the started tenants, the activity reports and the metering use. |

With several `OperatorStores`, one `OperatorAudience` addresses everything the product reports, whichever operator reads it.

A product that uses only `AddBoxOfficeOffering` or `AddBoxOfficeMetering`, without `AddBoxOffice`, sets the operator audience on `OfferingOptions`:

```csharp
builder.Services.Configure<OfferingOptions>(options => options.OperatorAudience = "direct");
```

The operator's catalog addresses the offers it publishes to the product it sells:

```csharp
builder.Services.Configure<CatalogOptions>(options => options.ProductAudience = "studio");
```

The operator subscribes to the product's outbox for itself, with the Chronicle subscription builder:

```csharp
await eventStore.Subscriptions.Subscribe(
    new EventStoreSubscriptionId("studio"),
    "Studio",
    subscription => subscription.ForAudience("direct"));
```

## Usher, Notes and Marquee

The same two ideas apply: the receiving side filters with an option, the publishing side addresses with another.

```csharp
builder.Services.AddUsher(usher =>
{
    usher.Audience = "studio";      // receive what the desk addresses to this application
    usher.DeskAudience = "direct";  // address what Usher publishes to the desk
});

builder.Services.AddNotes(notes =>
{
    notes.Audience = "studio";
    notes.CollectorAudience = "direct";
});

builder.Services.AddNoteCollecting(collecting => collecting.Audience = "direct");
```

Marquee and GuestList address and filter by the product they are configured for, so they need no option of their own. Marquee's own `Audiences` (a module or plan audience that decides who sees an announcement) are a different thing: they are a property of the announcement, not a tag on the outbox event.

## Limits

- A subscription that changes its filter applies the new filter to events from then on; events already forwarded stay in the inbox. An event published without an audience before a reader started filtering is never forwarded, so upgrade every publisher before its readers.
- Box Office subscriptions made before the id got its `boxoffice-` prefix are named after the operator store, may have no filter, and stay in Chronicle after an upgrade. Box Office ignores what they deliver when it is addressed to another product; an event without an audience is still handled. To stop the extra deliveries, call `eventStore.Subscriptions.Unsubscribe("<operator store>")` once, but only if no other part of the application uses that id.
- Chronicle filters in the kernel, so the kernel has to be a version that supports filtered subscriptions.
- Notes over the HTTP transport relays event content, not tags. The collector names the application by the store it relays from, and its answers travel back over HTTP, where nothing else can receive them.
