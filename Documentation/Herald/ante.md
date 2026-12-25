---
title: Send Ante's invitation emails
description: How an application that uses Ante sends the invitation email for both flows with Herald and no code of its own, how the email kinds and values map to templates, and how a rejection reaches the application.
---

Ante signs a token for every invitation a host gives it and publishes `InvitationTokenIssued`. It sends no email. `Cratis.Showrunner.Herald.Ante` is the part that does: a reactor turns each token into a Herald email, so an application that registers Herald and this package sends a complete invitation email with nothing else to write and no ledger of the tokens it asked for.

## Register it

```csharp
builder.Services.AddHerald(options => options.TemplatesFolder = "Emails");
builder.Services.AddHeraldAnte(options => options.PublicBaseAddress = "https://app.example.com");
```

`PublicBaseAddress` is the public origin of the proxy that handles `/invite/{token}`, with any deployment prefix. Registration fails at start when it is missing. The application's event store must receive Ante's outbox, as [Ante's host integration](https://github.com/Cratis/Ante) describes, for the reactor to see the tokens.

## What is sent

| Flow | Kind (configurable) | Template values |
|------|---------------------|-----------------|
| Join an organization | `invitation-to-join` | `invitation.link`, `organization.name`, `invitee.name`, `inviter.name`, `invitation.message`, `invitation.expires` |
| Create an organization | `invitation-to-create` | `invitation.link`, `invitee.name`, `inviter.name`, `invitation.message`, `invitation.expires` |

A value is given only when Ante has it: the invitee, inviter, message, language and organization name come from the invitation the application gave Ante, and the expiry is left out when Ante does not know it. A template declares the values it uses, so one that does not use a value ignores it. Change a kind or a value name in `HeraldAnteOptions` to keep the names the application already has.

The link is `{PublicBaseAddress}/invite/{token}`. The email is written in the language of the invitation, with Herald's usual fallback to the language without its region and then the default language, and goes to the address on the token. A token with no address, as an older Ante published, sends nothing.

## Once per token

Each email carries a key made from the invitation and a digest of its token. A redelivery or a replay of the same token queues nothing more. A reissued invitation is signed again with a new token, so it sends a new email, which is what a reissue is for. The key never holds the token.

## Rejections

Ante publishes `InvitationRejected` when it cannot accept an invitation, for example for an invalid recipient. The reactor passes each one to the application's `IInvitationRejections`. The default logs a warning. Register your own to tell the person who sent the invitation:

```csharp
builder.Services.AddSingleton<IInvitationRejections, TellTheInviter>();
```
