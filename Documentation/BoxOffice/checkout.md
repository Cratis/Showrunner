---
title: Buying through the operator's checkout
description: How a tenant buys an offer without leaving the product's own pages - the product asks, the operator opens the payment provider's checkout, and the seats come back as the operator's decisions.
---

A tenant buys seats or a plan in three steps, and only the first and last are in the product:

1. The customer chooses an offer in the product and clicks **Buy**.
2. The product tells the operator, which opens a checkout with its payment provider and answers with the address.
3. The product sends the customer to the provider, who returns them to the product once they have paid.

The product never sees a card, a price calculation or a payment. The operator owns the money and records the order; what the customer bought reaches the product afterwards as the operator's ordinary decisions, such as `SeatCapacitySet`, so there is nothing to reconcile.

## The exchange

| Event | From | Payload |
| --- | --- | --- |
| `CheckoutRequested` | product | `TenantId`; `Checkout: CheckoutId`; `Offer: OfferId`; `Interval: BillingInterval`; `ReturnPath: CheckoutReturnPath`; `Buyer: Person` |
| `CheckoutOpened` | operator | `TenantId`; `Checkout: CheckoutId`; `Url: CheckoutUrl` |
| `CheckoutRefused` | operator | `TenantId`; `Checkout: CheckoutId`; `Reason: CheckoutRefusal` |

They follow the rules in [Contracts](./contracts.md). The product appends `CheckoutRequested` under the operator's organization, and the operator answers in the tenant's namespace. `CheckoutId` ties an answer to the attempt, because a customer can start another before the first is answered.

`ReturnPath` is a path inside the product that starts with one slash, such as `/settings/plan`. It is not an address: the operator joins it to the product's own public address, so a product cannot send a customer to another site, and neither can anyone who tampers with the request. A path that is anything else is refused before it is recorded.

`CheckoutRefused` is for a reason retrying will not change: the offer is no longer sold, or the operator has no payment provider for the product. A checkout that failed to open for a reason worth another attempt is not answered, and the operator retries it.

## Start a checkout

`StartCheckout(Offer, Interval, ReturnPath)` is an Arc command and needs the same policy as seat management, `BoxOffice.ManageSeats`. It records `CheckoutStarted` in the tenant's stream, reports `CheckoutRequested`, and answers with the `CheckoutId`. It is allowed while the tenant is suspended, because buying is how a suspended tenant gets out of it.

`CurrentCheckout.Latest` is an observable query for the tenant's latest attempt. It reports `Waiting` until the operator answers, then `Open` with the address, or `Refused` with the reason. Only the latest attempt is kept: an answer to an attempt that has been replaced changes nothing.

## In React

`BoxOfficeProvider` does all of this for a product that uses [the React components](./react.md). A `PortalButton` with the `buy` or `changePlan` intent and an `offer` starts the checkout, waits for the answer, and sends the customer to the provider in the same tab, so the provider's return brings them back to the page they were on. Nothing more is needed in the product, and the product needs no customer portal.

```tsx
<PortalButton intent={PortalIntent.buy} offer={offer.id} interval={BillingInterval.yearly} label='Buy' />
```

`useBoxOfficeContext().buy(offer, interval)` does the same from your own control. A button with any other intent, or without an offer, still opens [the customer portal](./portal.md) when the product has one.

## What the operator does

The operator subscribes to `CheckoutRequested`, prices the offer, has its payment provider open a checkout whose return address is the product's public address plus `ReturnPath`, and appends `CheckoutOpened`, or `CheckoutRefused`. It records the order when the provider confirms the payment, and publishes the new capacity. Direct does this; an operator of another shape implements the same three events.
