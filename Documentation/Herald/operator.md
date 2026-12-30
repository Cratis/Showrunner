---
title: Let an operator manage a product's email
description: How a product declares the email kinds it sends, accepts an operator's templates, look and sender, sends an email on an operator's request, and reports each outcome, with Herald still working alone from files.
---

An operator application, such as Cratis Direct, manages several products. Each product sends its own email through its own Herald, and the operator wants to see which emails a product sends, change their wording and look, ask for one to be sent, and learn what became of it. Herald supports that through public events between the product and the operator. A product that configures none of it behaves exactly as before: templates come from files, the look and the sender from configuration, and nothing is published.

SMTP settings and credentials are never part of any event. They stay in the product's configuration and secrets.

## Turn it on

```csharp
builder.Services.AddHerald(options =>
{
    options.Operator.Product = "fjord-ledger";            // the id events between the product and its operator are appended under
    options.Operator.OperatorAudience = "operator";       // the audience the product reports to
    options.Operator.OperatorStores = [ "Direct" ];       // the operators whose outbox the product reads
    options.Operator.Environment = "production";
    options.Operator.RequestableKinds = [ "welcome", "trial-ending" ];
});
```

`Reports` is on when `Product` and `OperatorAudience` are set. Listening is on when `OperatorStores` is set. Without an audience the product publishes nothing, because every contract event requires one.

## What the product tells the operator

| Event | When |
|-------|------|
| `EmailKindsDeclared` | Once per change: each kind with its languages, whether subject and preview exist, the values it accepts and which are required, whether the operator may request it, the look and the sender's display name. The latest declaration of the configured environment counts. |
| `EmailDeliveryReportedSent`, `EmailDeliveryReportedFailed`, `EmailDeliveryReportedBounced` | The outcome of an email that came from, or concerns, the operator. An operator-requested email ends in exactly one of them. Set `PublishAllOutcomes` to publish the outcome of every email. A bounce is published whenever the application reports one with `emails.Bounced(...)`. |
| `EmailRefused` | A template, look, sender or request the product refused, with the reason and the request id. The previous template stays in force. |

None of them holds a recipient, a value or a credential. Starting a host publishes one declaration, and a repeat start with the same templates publishes nothing: the declaration is compared with the last one in the outbox.

## What the operator sends the product

| Event | Effect |
|-------|--------|
| `EmailTemplateDefined` | Defines the subject, preview and body of a kind in a language. |
| `EmailTemplateRemoved` | Removes the override, so the file shipped with the application counts again. |
| `EmailLookSet` | Sets the brand color and footer. |
| `EmailSenderSet` | Sets the display name, address and reply-to. |
| `EmailServerSet` | Sets the mail server: host, port, security, user name and password. It is used in place of `HeraldOptions.Smtp` until replaced. |
| `EmailRequested` | Asks the product to send an email. |

Herald resolves in layers: the operator's override, then the file, then nothing. Each template is validated against the kind's manifest when it arrives, with the rules of a file: declared values only, the supported constructs, no unescaped output. The decisions are recorded in the product's own event store, so the product answers from what it recorded also when the operator is unreachable. A refused override is reported and leaves the previous one in force.

The mail server an operator sets is the one place a credential travels. The password is protected under the compliance subject of the event, and it crosses a Chronicle federation link only when the operator has let `EmailServerSet` carry protected values on that link; the product stores it protected again and uses it only to sign in to the server. A product that lets an operator set its server needs no `Smtp` configuration, and one that has both uses the operator's. Until one exists, a send fails and is retried, naming that no server is set and never a credential.

An `EmailRequested` goes through the same `IEmails.Send` path as an application call, so rendering, queueing, retries and the facts are identical. It is idempotent by request id: a redelivered request queues nothing. The product allows only the kinds in `RequestableKinds`, so an operator cannot send an arbitrary kind. A request for another kind, with an invalid address or without a required value, is refused and reported, never sent. The recipient, their name and the values are personal data and are protected under the compliance subject of the event.
