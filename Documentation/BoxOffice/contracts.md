---
title: Public event contracts in Cratis Showrunner Box Office
description: The public events Box Office exchanges between an operator such as Direct and a managed product, their payloads, and how each replaces a v1 Admin contract.
---

`Cratis.Showrunner.BoxOffice.Contracts` holds the public events an operator and a managed product exchange about tenants. The operator, such as Direct, decides what a tenant may do and publishes it. The product honors it and publishes what happens in it. Both sides reference this package.

## Rules every contract follows

- **The organization is the event source.** Every tenant-scoped event, in both directions, is appended under the organization's `OrganizationId`: a GUID in its lowercase, hyphenated `D` form. It is the operator's own identity for the organization, and it is event context, not a field in the payload. The product answers under the same id it received.
- **Product-wide events have their own event source.** `OfferingDeclared` and `DefaultOfferingDeclared` are appended under the product's `ProductId`. `OfferPublished` and `OfferWithdrawn` are appended under the offer's `OfferId`. Neither id is in a payload.
- **Every tenant-scoped payload carries `TenantId`.** It is the name of the tenant's Chronicle namespace in the product. In Direct it is the lobby's tenant name. The operator serves many tenants, and the product appends each event in the namespace `TenantId` names. The product-wide events have no tenant.
- **Nothing is nullable unless added to an existing event.** A property added after release is a nullable concept, so events published before it read as having none (`Origin` on `TenantRegistered` and `TenantClosing`). An optional collection is empty, and an unknown value is the concept's `NotSet`. An entitlement without an end date uses `EntitlementEnd.Never`.
- **No timestamps that repeat the event's own time.** When something happened is the event's `Occurred`. The only dates in payloads are business dates: a trial's last day, an entitlement's last day, and the metered or summarized day.
- **Every event is `[Public]`, and none names an origin store.** No contract shares a name with a private event. Direct's private events keep their `Customer…` names. Both sides subscribe explicitly to the store they read from.
- **The schemas are guarded.** `EventSchemas.snapshot.json` holds every event's schema, and `ReleasedEventSchemas.json` lists the generations that are released and so can never change. Changing a released event takes a new generation and a migration.

Namespaces are relative to `Cratis.Showrunner.BoxOffice.Contracts`. Concepts are `ConceptAs<string>` unless noted.

## Operator to product

| Event | Namespace | Payload |
| --- | --- | --- |
| `TenantRegistered` | `Tenants` | `TenantId`; `Name: TenantName`; `Creator: Person`; `CreatorRole: TenantRole`; `Origin: OriginReference?` |
| `TrialOpened` | `Trials` | `TenantId`; `Ends: TrialEnd`; `Seats: SeatCount` |
| `TrialEndMoved` | `Trials` | `TenantId`; `Ends: TrialEnd` |
| `TrialClosed` | `Trials` | `TenantId`; `Closure: TrialClosure` (`Expired`, `EndedEarly`, `Converted`) |
| `SeatCapacitySet` | `Seats` | `TenantId`; `Capacity: SeatCount`; `Until: EntitlementEnd`; `Source: SeatCapacitySource` (`Grant`, `Purchase`) |
| `ModuleGranted` | `Entitlements` | `TenantId`; `Module: ModuleId`; `Until: EntitlementEnd` |
| `ModuleTrialGranted` | `Entitlements` | `TenantId`; `Module: ModuleId`; `Ends: TrialEnd` |
| `ModulePreviewOpened` | `Entitlements` | `TenantId`; `Module: ModuleId`; `Until: EntitlementEnd` |
| `ModuleRevoked` | `Entitlements` | `TenantId`; `Module: ModuleId` |
| `AllowanceSet` | `Compute` | `TenantId`; `Meter: MeterId`; `Quantity: MeterQuantity`; `Period: AllowancePeriod` (`Day`, `Month`); `Overage: OverageBehavior` (`Block`, `Park`) |
| `TenantSuspended` | `Tenants` | `TenantId`; `Cause: SuspensionCause` (`TrialEndedWithoutSeats`, `PaymentOverdue`, `AdministratorDecision`) |
| `TenantReinstated` | `Tenants` | `TenantId` |
| `TenantClosing` | `Tenants` | `TenantId`; `Origin: OriginReference?` |
| `CheckoutOpened` | `Checkout` | `TenantId`; `Checkout: CheckoutId`; `Url: CheckoutUrl` |
| `CheckoutRefused` | `Checkout` | `TenantId`; `Checkout: CheckoutId`; `Reason: CheckoutRefusal` |

- `TenantRegistered` asks the product to create the tenant. The creator is a `Person`: identity provider, subject, name and email. The product answers with `TenantProvisioned`, and the operator starts the trial's clock from that, not from registering.
- `Origin` is the operator's reference to where the tenant came from. Cratis Direct, for example, uses the Lobby invitation ID. The reference must differ for every registration and be identical on the registration and on every delivery of its closing.
- `SeatCapacitySet` carries the total the tenant may now assign, not the amount added. Granted or bought seats replace the trial seats, so a tenant on a trial of 3 that is granted 5 has 5, not 8.
- A suspended tenant is read-only in the product until `TenantReinstated`. A trial that ends without seats suspends the tenant with `TrialEndedWithoutSeats`.
- `TenantClosing` tells the product to tear the tenant down.
- The operator states the origin on the closing itself; Box Office never looks it up. Box Office passes the origin on unchanged, and a blank value counts as no origin.
- `CheckoutOpened` and `CheckoutRefused` answer a product's `CheckoutRequested`; see [Buying through the operator's checkout](./checkout.md).

## Operator, product-wide

These concern no single tenant. They let a product show its plan page without calling the operator.

| Event | Namespace | Event source | Payload |
| --- | --- | --- | --- |
| `OfferPublished` | `Offers` | `OfferId` | `Name: OfferName`; `Modules: IEnumerable<ModuleId>`; `IncludedSeats: SeatCount`; `Prices: IEnumerable<OfferPrice>` |
| `OfferWithdrawn` | `Offers` | `OfferId` | none |

An `OfferPrice` is an `Interval: BillingInterval` (`Monthly`, `Yearly`), an `Amount: PriceInMinorUnits` (cents, not a decimal) and a `Currency: CurrencyCode`. Publishing an offer again with the same `OfferId` changes it. A withdrawn offer is no longer sold; tenants that have it keep it.

## Product to operator

| Event | Namespace | Event source | Payload |
| --- | --- | --- | --- |
| `OfferingDeclared` | `Offering` | `ProductId` | `Modules: IEnumerable<ModuleDeclaration>`; `Meters: IEnumerable<MeterDeclaration>`; `Seats: SeatLicensing` (`NotLicensed`, `PerUser`) |
| `DefaultOfferingDeclared` | `Offering` | `ProductId` | `Offer: OfferName` |
| `TenantProvisioned` | `Tenants` | `OrganizationId` | `TenantId` |
| `TenantsKnown` | `Tenants` | the stream `tenants` | `Tenants: IEnumerable<KnownTenant>` (`TenantId`, `Name: TenantName`) |
| `CheckoutRequested` | `Checkout` | `OrganizationId` | `TenantId`; `Checkout: CheckoutId`; `Offer: OfferId`; `Interval: BillingInterval`; `ReturnPath: CheckoutReturnPath`; `Buyer: Person` |
| `TenantStartedOnOffer` | `Tenants` | `OrganizationId` | `TenantId`; `Offer: OfferName`; `Seats: SeatCount`; `Modules: IEnumerable<ModuleId>` |
| `SeatTaken` | `Seats` | `OrganizationId` | `TenantId`; `Holder: Person` |
| `SeatReleased` | `Seats` | `OrganizationId` | `TenantId`; `Holder: Person` |
| `ActivitySummarized` | `Activity` | `OrganizationId` | `TenantId`; `Day: ActivityDay`; `ActiveUsers: ActiveUserCount`; `Sessions: SessionCount`; `SignIns: SignInCount` |
| `TenantNotProvisioned` | `Tenants` | `OrganizationId` | `TenantId`; `Reason: NotProvisionedReason` |
| `SeatHolderActive` | `Activity` | `OrganizationId` | `TenantId`; `Holder: Person`; `Day: ActivityDay` |
| `ComputeDayClosed` | `Compute` | `OrganizationId` | `TenantId`; `Day: ComputeDay`; `Usage: IEnumerable<MeterUsage>` |
| `ComputeDayCorrected` | `Compute` | `OrganizationId` | `TenantId`; `Day: ComputeDay`; `Usage: IEnumerable<MeterUsage>` |
| `AllowanceExhausted` | `Compute` | `OrganizationId` | `TenantId`; `Meter: MeterId`; `Day: ComputeDay`; `Overage: OverageBehavior` |

- A product publishes `OfferingDeclared` once per change to what it sells, not on every start.
- `DefaultOfferingDeclared` names the offer of the catalog a new tenant starts on, and is published once per change, next to `OfferingDeclared`. A product that has no default publishes none.
- `TenantStartedOnOffer` says the product started a tenant on its default offering by itself, with the seats and modules that offer includes. The operator does not confirm it; it may change what the tenant has afterwards. Starting the same tenant again publishes it once. See [Offering](./offering.md#starting-a-tenant-on-the-default-offering).
- `Usage` is empty when nothing was used. A `MeterUsage` pairs a `MeterId` with a `MeterQuantity` in the meter's unit.
- `ComputeDayCorrected` replaces the usage of `ComputeDayClosed` for the same day; it carries the corrected totals, not a difference.
- `ActivitySummarized` is published once a day per tenant.
- `TenantNotProvisioned` says the product refused to create the tenant for a reason that retrying will not change, such as a name it already uses. A failure worth another attempt is not published; the product retries it. See [The product side](./product.md#creating-tenants).
- `SeatHolderActive` says a person was active in the tenant on a day, in UTC. It is published at most once per person and day, so the operator can show when the person was last seen. See [The product side](./product.md#reporting-activity).

## Personal data and compliance subjects

`PersonName` and `Email` are marked `[PII]`, with compliance details explaining why Box Office keeps each value. Chronicle generates compliance metadata for every nested `Person`, including the holder in `SeatTaken`, `SeatReleased` and `SeatHolderActive`, and the creator in `TenantRegistered`. The private `SeatAssigned`, `SeatUnassigned` and `TenantCreatorIdentified` facts use the same concepts. Chronicle's compliance pipeline encrypts these fields on new appends; this is field-level protection, not encryption of the whole person record.

Every append carrying a person must also supply `PersonSubjects.For(person)` as its **subject**. This is separate from the organization or tenant **event source**, which does not change. Box Office's seat commands, seat reporter, activity reporter and tenant-creator recording supply it. The operator owns the `TenantRegistered` append outside this repository and must supply the creator's subject too:

```csharp
await outbox.Append(
    organization,
    new TenantRegistered(tenantId, name, creator, creatorRole),
    subject: PersonSubjects.For(creator));
```

The helper hashes the UTF-8 JSON string pair `[IdentityProvider, IdentityProviderSubject]` with SHA-256, and prefixes its lowercase hex digest with `box-office-person-`. JSON preserves the identity boundaries even when values contain delimiters. Names, emails, organizations and tenants are not inputs: changing a display name or email does not change the key, and people from different identity providers do not share it. The subject travels unencrypted, so it contains neither the raw provider subject nor contact details. It is still a stable, linkable identifier, not anonymous data. Identity-provider fields in the payload are not marked PII by this change. The hash is unsalted: when an identity provider uses guessable subjects, such as email addresses or sequential ids, someone who can read the event store can hash candidate identities and match them against stored subjects, even after erasure. Prefer identity providers with opaque, random subjects.

For erasure, compute the same subject from the person's original identity provider and provider subject. Have the configured Chronicle compliance process delete that subject's encryption key in **every event store and namespace** that holds their events, including operator and product copies. One person's key is not the tenant's key; erasing that person must not erase unrelated seat holders. The subject comes from the identity provider and provider subject the caller supplies when assigning a seat, so a mistyped provider subject encrypts that person's data under a key their real identity does not reach. Assign seats from the identity provider's own values rather than typed input. Other stores, read models and downstream copies need their own erasure handling.

This is forward-only protection. Adding PII metadata does **not** encrypt historical plaintext, repair historical subjects, or erase existing read models. Events written before this change can retain plaintext names and emails and may use a tenant-level default subject. Keep those outside any claim of person-level erasure until a separately planned migration or cleanup covers them. See [Chronicle's PII guidance](https://www.cratis.io/docs/chronicle/compliance/pii) for the supported metadata update and historical-data boundary.

## Mapping from the v1 contracts

Box Office replaces the v1 `Admin.Contracts` events the operator sent to a product. The first table lists every v1 contract and what replaces it. The second lists Direct's own facts about seats, trials and suspension, so each maps one to one.

| v1 contract | Replacement | What changes |
| --- | --- | --- |
| `OrganizationRegisteredForTenant(Tenant)` | `TenantRegistered` | Carries the name, the creator and the creator's role. The organization is the event source, as before. |
| `TrialEndChangedForTenant(Tenant, Expiration)` | `TrialEndMoved` | Names the trial, not the seat it moved. `Ends` is a `TrialEnd`. |
| `SeatsGrantedToTenant(Tenant, Sku, Quantity, Expiration)` | `SeatCapacitySet` | Carries the resulting capacity and its source. The product no longer assigns a seat to every user. |
| `TenantDeleted(Tenant)` | `TenantClosing` | Names the fact the product acts on: the organization is being deleted, so the product tears the tenant down. |
| `AnnouncementPublishedToAllTenants`, `AnnouncementAmendedForAllTenants`, `AnnouncementWithdrawnFromAllTenants` | Not Box Office | Announcements are a separate part. |
| `TermsAndConditionsPublished`, `PrivacyPolicyPublished`, `LegalDocumentsPublished` | Not Box Office | Legal documents are not licensing. |
| `TrialOfferedForInvitation(TrialDays)` | `TrialOpened` | The trial opens when the tenant is provisioned, with its end date, not at invitation. |

| Operator fact in Direct | Box Office event |
| --- | --- |
| `CustomerOrganizationRegistered` | `TenantRegistered` |
| `CustomerOrganizationProvisioned` (the product's report) | `TenantProvisioned` |
| `CustomerTrialStarted` | `TrialOpened` |
| `CustomerTrialEndMoved` | `TrialEndMoved` |
| `CustomerTrialEnded` | `TrialClosed` (`Expired` for the automatic end, `EndedEarly` for an administrator) |
| `CustomerSeatsGranted`, `CustomerSeatsRevoked` | `SeatCapacitySet` (the resulting total) |
| `CustomerSeatAssigned` | `SeatTaken` |
| `CustomerSeatReleased` | `SeatReleased` |
| `RecordCustomerActivity` | `ActivitySummarized` |
| The product turning read-only | `TenantSuspended` and `TenantReinstated` |
| `CustomerOrganizationDeletionStarted` | `TenantClosing` |

`ProductId` and `OrganizationId` are the operator's own GUID identities, so Direct appends under the ids it already has. Direct's private events keep their `Customer…` names, so no contract here shares a name with one.
