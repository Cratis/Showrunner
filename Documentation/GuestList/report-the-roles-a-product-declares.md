---
title: Report the roles a product declares
description: Have a product tell its operator, one fact per change, which roles it declares and what its commands and queries require, from Arc's authorization manifest or any source.
---

A product declares who may do what: the roles it uses, and which roles each command and query names. This page makes it tell the operator, so the operator can show which roles exist and what they mean before anyone assigns one. Like [what the model declares](./report-what-the-model-declares.md), it reports a change when there is one and only the change: nothing is polled, nothing ticks and the operator never claims the product is connected.

Reporting the roles does not grant a role to anybody. Who holds a role is decided and recorded by [Cratis Identity access control](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/README.md), which reads what the product declares.

## Report from the product

The reporting is part of `Cratis.Showrunner.GuestList`. Register it beside `AddGuestList`:

```csharp
builder.Services.AddGuestList(options =>
{
    options.Product = "ledger";
    options.OperatorAudience = "operator";
    options.Environment = "Production";
});
builder.Services.AddGuestListRoles();
```

The roles come from `IDeclaredRoles`. The default, `ArcDeclaredRoles`, reads the `IAuthorizationManifest` of Cratis Arc, so a product that declares its roles the way Arc describes in [declaring roles](https://github.com/Cratis/Arc/blob/main/Documentation/backend/csharp/declaring-roles.md) reports them without more:

```csharp
/// <summary>Runs the workspace.</summary>
[Carries("cratis-identity:access-administrator")]
public class Maintainer : Role;

[Command]
[Roles<Maintainer>]
public record RenameWorkspace(string Name);
```

Roles declared as types, with `[DeclareRole]` and with the builder are in the manifest, and so is every role a command or a query names without a declaration, with an empty description. The manifest is found by name, so the same build works with an Arc that has it (25.61.0 and later) and with one that has not: without it nothing is declared and nothing is reported.

For an application that is not built on Arc, or that keeps its roles somewhere else, register an `IDeclaredRoles` before `AddGuestListRoles`. `InMemoryDeclaredRoles` holds what it is given:

```csharp
var roles = new InMemoryDeclaredRoles();
roles.Set(
    [new DeclaredRole("Maintainer", "Runs the workspace", ["Reader"], false), new DeclaredRole("Reader")],
    [new DeclaredOperation("Command", "Workspaces.Rename", ["Maintainer"], [], [], false)]);
services.AddSingleton<IDeclaredRoles>(roles);
```

`RoleReporter` compares what is declared now with what the product last reported for its environment and appends the difference to the outbox, one fact per change, see [Contracts](./contracts.md#role-events). It uses the product, environment, operator audience and retry interval of `GuestListOptions`.

- **Read from the outbox.** What was last reported is read from the facts in the product's own outbox. A restart, a second instance or a build that declares the same reports nothing again. Declaring the same things in another order is not a change.
- **Never in the way of the host.** Reporting runs in the background. When Chronicle cannot be reached it tries again every `RetryInterval` and the host starts regardless.
- **Idempotent.** The facts of one report are appended together under a key made from their content and the last fact reported before them, so two instances starting together append them once.
- **Per environment.** Facts of other environments are passed over when the last report is read.

## Read it as an operator

The operator's host subscribes to the product's published events and appends them to the event log that the authoring read models read. `Cratis.Showrunner.GuestList.Authoring` builds `ProductRoles` from them:

| Read model | Built from | Answers |
| --- | --- | --- |
| `ProductRoles` | the role and operation facts | For each environment, the roles the product declares, ordered by name, with their description, what they carry and whether only the operator may assign them, and what every command and query requires |

`DeclaredAt` of an environment is when it last reported a change. An environment that has not reported is not in the list, which is all the operator knows; it is not a statement that the product is down.

## When it does not report

| You see | Cause |
| --- | --- |
| `ProductRoles` is empty for a product | The product has not reported: it declares no roles and has no authorized operations, it does not call `AddGuestListRoles`, or its Arc is older than 25.61.0 |
| A role has no description | It is named by a command or a query and declared nowhere |
| A change is not shown | Only a different declaration is a change; the same things in another order are not |
