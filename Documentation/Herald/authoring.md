---
title: Manage a product's email as an operator
description: How an operator application hosts Herald's authoring package to define a product's templates, look and sender, ask it to send an email, read what it declared and what became of its emails, and preview an email with the renderer the product uses.
---

[Let an operator manage a product's email](./operator.md) describes what a product does. `Cratis.Showrunner.Herald.Authoring` is the other side: the commands, queries and outbox an operator application hosts, so it does not have to write its own and its previews cannot drift from what the product sends. It works in any Arc and Chronicle application, like `GuestList.Authoring`, and without Cratis Direct.

Nothing here changes Herald in a product. A product that has no operator still works from files and configuration.

## Host it

```csharp
builder.Services.AddHeraldAuthoring(options =>
{
    options.ProductStores = [ "FjordLedger" ];   // the event stores of the products that report to this operator
    options.Audience = "operator";               // the audience the products report to: their OperatorAudience
});

builder.Services.AddArcAuthorizationPolicy<AdmitAdministrators>(HeraldAuthoring.ManagePolicy);
builder.Services.AddArcAuthorizationPolicy<AdmitAdministrators>(HeraldAuthoring.ReadPolicy);
```

Both policies default to nobody: a host that registers none can neither change nor read anything. Without `ProductStores` the operator can decide and request but reads nothing back.

## What an operator can do

| Command | Decides |
|---------|---------|
| `DefineEmailTemplate` | The subject, preview text and body of a kind in a language, in place of the product's own. |
| `RemoveEmailTemplate` | That the product's own template is used again. |
| `SetEmailLook` | The brand color and footer shared by every email of a product. |
| `SetEmailSender` | The display name, address and reply-to of a product's emails. It carries no credential. |
| `RequestEmail` | That a product sends one email of a kind it allowed. The recipient and values are personal data and are protected where they are recorded. |

Each carries the product, the environment and a request id the caller chooses, so a retried command decides once. The product checks every template against the rules of its kind and tells the operator when it refuses one: read it with `ProductEmailRefusals`, by the request id.

| Query | Shows |
|-------|-------|
| `ProductEmailKinds` | What the product declared, per environment: its kinds, their languages and values, the look and the sender name. |
| `ProductEmailTemplates` | What the operator decided: the templates, looks and senders in force. |
| `ProductEmailOutcomes` | What became of the emails that came from, or concern, the operator: sent, failed or bounced, with no recipient and no value. |
| `ProductEmailRefusals` | What the product refused, and why. |
| `EmailPreview` | An email rendered from the template the operator defined, or from a draft, with sample values. |

The queries are live: each observes its read model, and the TypeScript proxies in `@cratis/showrunner.herald.authoring` give a screen hooks for them and for the commands.

## How a decision reaches the product

The commands record the operator's own facts in the stream of the product. One reactor, `HeraldOutbox`, publishes each as the public event of the contract, in the order it was decided, in one stream under the product and addressed to that product's audience, so no other product receives it. Each publication carries an idempotency key made from the delivery, so a redelivery or a replay appends nothing a second time.

| Decision | Published as |
|----------|--------------|
| `EmailTemplateDecided` | `EmailTemplateDefined` |
| `EmailTemplateRemovalDecided` | `EmailTemplateRemoved` |
| `EmailLookDecided` | `EmailLookSet` |
| `EmailSenderDecided` | `EmailSenderSet` |
| `EmailRequestDecided` | `EmailRequested` |

Going the other way, the operator's event store subscribes to each product's outbox, narrowed to the operator's audience, and a translator records what the product reported as the operator's own facts, once each: its declarations, its refusals and the outcomes of its emails. The queries above read those facts.

## Previews are what the product sends

`EmailPreview` and `EmailPreviewer` render with Herald's own `EmailRenderer`, the code a product renders its emails with. The template is checked against the rules of the kind the product declared, as the product checks it, and a template that breaks them is returned as a problem to read, never an exception. A preview made from the same template, values and look is the email the product sends, byte for byte; a specification proves it.

Sample values are given as a JSON object of text by value name, such as `{"invitation.link":"https://example.com/join"}`. A test send is a `RequestEmail` for an address of your own: the product sends it.
