---
title: Grants, capabilities and the tunnel contract
description: The contract between a consumer such as Cratis Direct, the control plane and an environment - session-bound grants the environment owns, the capability catalogue, discovery with describe, streaming channels and the revision of the tunnel contract.
---

This page is the contract for agent sessions and other holders that **read and write** an environment through the control room. A consumer builds against the grant API in the control plane; the environment owns and enforces every grant.

## Contract revision

The tunnel contract has a revision, `ControlRoomContract.Revision`. It is `2` with grants. An environment states its revision in its `Hello` and in `describe`.

| Revision | What it adds |
| --- | --- |
| 1 | The six typed operations, one signed grant per request |
| 2 | Grants as resources the environment owns, capabilities, `describe`, grant lifecycle frames, streaming channels, per-request proofs, the person and the agent on every call |

An environment on revision 1 answers `describe`, `grant.put`, `grants.list` and `grants.revoke` with `unknown-operation`, and does not report a revision in its `Hello`. A consumer treats a missing revision as 1, hides every agent feature for that environment and keeps using the six operations. An environment on revision 2 keeps answering the revision 1 operations under their old names, mapped to capabilities (see [migration](#migrating-from-allowed-operations)).

## Grants

A grant gives a holder some capabilities on an environment. It is:

- **Bound to a holder**: a `session`, a `journey` or a `person` (`ControlRoomGrantKinds`), plus the agent acting for it. It lasts until the holder ends, or until `notAfter`. There is no limit of minutes.
- **Signed once** by the control plane (`ControlRoomGrants.SignDefinition`) and **stored by the environment** as a `ControlRoomGrant` resource, in the namespace of its `ControlRoom`. The environment accepts a grant only after creating the resource.
- **Owned by the environment.** The owner lists it with `kubectl get controlroomgrants` and removes it with `kubectl delete controlroomgrant <name>`. Credentials minted for the grant are owner-referenced to it, so they go with it.
- **Used through proofs.** Each request carries a small per-request signed proof (`ControlRoomGrant`) that names the stored grant in `GrantId`. The environment checks the proof, the replay of its request id, and then the stored grant: it must be `Active`, inside `notAfter`, and the capability and target must be inside what it gives (`ControlRoomGrantAdmission`).

```json
{
  "id": "g-7f3a",
  "audience": "<environment identity>",
  "holderKind": "session",
  "holderId": "session-123",
  "actor": "claude-code",
  "onBehalfOf": "<person subject>",
  "capabilities": [
    { "name": "pods.logs", "target": "shop/*" },
    { "name": "chronicle.write", "target": "observers/Orders*", "limits": {} },
    { "name": "mongo.write", "target": "shop", "limits": { "operations": ["update"], "collections": ["shop.orders"], "maximumDocuments": 20 } }
  ],
  "notAfter": null,
  "issuedAt": "2026-05-01T10:00:00Z",
  "issuedBy": "<person subject>",
  "approvedBy": "",
  "reason": "Investigate stuck order observer"
}
```

`notAfter: null` means *with the holder*: the grant ends when the consumer revokes it because the session or journey ended.

### Refusals

Every refusal has a stable error code (`ControlRoomErrors`):

| Code | Meaning |
| --- | --- |
| `unknown-operation` | The environment does not know the operation. An older environment, or a name that is not a capability |
| `not-allowed` | The environment's policy does not offer the capability at all |
| `no-grant` | The proof is unsigned, expired, signed by someone else, or for another request |
| `replayed` | The proof's request id was already run. Seen ids are kept per grant and survive an operator restart |
| `grant-not-found` | The environment holds no grant with that id |
| `grant-mismatch` | The proof names another grant than the one it was made for, or the grant is for another environment |
| `grant-revoked` | The grant, or its write capabilities, were revoked |
| `grant-expired` | The grant ran past `notAfter` |
| `capability-not-granted` | The grant does not give the capability |
| `target-not-granted` | The grant gives the capability, but not on that target |
| `policy-denied` | The environment's policy does not allow the grant, the capability in it, its length, or the holder kind |
| `write-needs-person` | A write capability was asked for by an agent, or without a person who issued it |
| `too-many-requests` | The grant has used its concurrency or bandwidth |
| `channel-closed` | A channel was closed because its grant ended |
| `limit-exceeded` | A limit of the grant, such as the documents a write may affect |
| `invalid-request`, `failed`, `cancelled` | As before |

### Revoking

Revoke takes effect at once, from either side: the plane's `RevokeGrant`, `kubectl delete`, expiry, or the holder ending. It refuses new requests, cancels running ones, closes open channels with `channel-closed` and removes the minted credentials. A grant's write capabilities can be revoked on their own while reading goes on (`WriteRevoked`).

Stage Manager reports every change of a grant's state up the tunnel in a `GrantState` frame, and sends the full set again after a reconnect, so the plane never holds a grant the environment has dropped. A deletion made with kubectl shows in the plane as revoked, with `RevokedBy = environment`.

## Capabilities

A capability is a name with an access (`read` or `write`) and what enforces it: a **typed** operation, a **tool pod** with credentials minted from the grant (so kubectl, the Chronicle CLI or mongosh, and the system they touch, enforce it), a **stream**, or the grant resource itself. `ControlRoomCapabilities.All` is the catalogue; a grant names capabilities or globs (`chronicle.*`, `*`). **Writing is always a person's decision**: a write capability is refused unless a person issued the grant.

| Resource | Read | Write |
| --- | --- | --- |
| Environment | `env.status`, `env.metrics`, `env.events` | none |
| Workloads | `workloads.list` | `k8s.restart`, `k8s.scale`, `k8s.rollback`, `k8s.set-image`, `pods.delete` |
| Pods | `pods.list`, `pods.logs` (follow) | `pods.exec` |
| Kubernetes | `k8s.events`, `k8s.describe`, `k8s.read` (no Secrets) | `k8s.write` |
| Performance | `performance.get`, `performance.history` | `performance.set-image`, `performance.rollback`, `performance.pause`, `performance.rotate-signing-keys`, `performance.set-lifetime` |
| Production | `production.get`, `chronicle.health` | `production.set-version`, `production.scale`, `chronicle.restart` |
| Chronicle | `chronicle.read` | `chronicle.write` |
| MongoDB | `mongo.read`, `mongo.stats` | `mongo.write`, `mongo.backup-now` |
| Understudy | `backup.catalog`, `backup.status` | `backup.run-now`, `backup.suspend`, `backup.download` |
| Restore and Rehearsal | `restore.status`, `rehearsal.results` | `restore.run`, `rehearsal.run-now` |
| Vault | `vault.status` | `vault.unseal`, `vault.snapshot` |
| Certificates and Ingress | `certificates.list`, `ingress.list` | `certificate.renew` |
| Remedies | `remedies.list` | `remedy.run` |
| Watchdog | `watchdog.report` | `watchdog.run-now` |
| Grants | `grants.list` | `grants.revoke` |

A capability in the catalogue is not necessarily one the environment can run today: `describe` reports what the environment **offers**, which is what its policy allows and its operator implements. Build tools and grant dialogs from `describe`, never from the catalogue.

### Discovery: `describe`

The `describe` operation (no capability needed; it is answered to any valid proof) returns a `ControlRoomDescription`:

- `revision`, `version`
- `read` and `write`: the offered capabilities, each with `name`, `resource`, `enforcement`, `description`, `operation`, the JSON Schema of its `request` and of its `answer`, and the policy that applies (`grantable`, `holders`, `maximumMinutes`, `withHolder`, `needsSecondApprover`)
- `namespaces`, `productions`, `eventStores`, `databases` within reach
- `maximumActiveGrants`, `agentSessions` (whether agent sessions are allowed at all)

It lists only what the environment's `ControlRoom` spec allows. An agent tool surface is built from it.

### Policy: `ControlRoom.spec.capabilities`

The environment owner says which capabilities may be granted, to whom, and for how long:

```yaml
spec:
  capabilities:
    - capability: "pods.*"        # a name or a glob; the most specific rule wins
      holders: [session, person]  # who it may be granted to; empty is all
      maximumMinutes: 480         # 0 is no ceiling
      withHolder: true            # may it last as long as the holder
      approval: false             # a second person must approve
    - capability: "chronicle.write"
      holders: [session]
      maximumMinutes: 60
      approval: true
  maximumActiveGrants: 20
  agentSessions: true
```

A capability no rule names is not offered. `allowedOperations` still works: each operation maps to its capability (`status` → `env.status`, `restart-deployment` → `k8s.restart`, ...) and is offered to every holder kind, with writes to persons only.

## Plane API for consumers

All in `Cratis.Showrunner.ControlRoom.Plane.Granting`, authorized by the `ControlRoomPlane.Policy` policy, and generated as typed proxies in `@cratis/showrunner.control-room` (`Granting/`). A grant's history is the events of its event source, which is the **grant id**.

### Commands

| Command | Does |
| --- | --- |
| `IssueGrant(GrantId, Environment, HolderKind, HolderId, Actor, Capabilities[], NotAfter?, Reason, ApprovedBy)` | Signs the grant, has the environment store it, and only then records `ControlRoomGrantIssued`. The caller chooses `GrantId` (lowercase letters, digits and dashes), so a retry is safe: a second command with the id of an existing grant is invalid. `NotAfter` null means *with the holder*. A write capability needs a **person**: a caller whose token carries an `act` claim is refused with `write-needs-person` (the agent recorded is the one in the token, not the `Actor` argument). The environment's policy is checked next and its refusal is returned as `ErrorCode` and recorded as `ControlRoomGrantRefused` |
| `ExtendGrant(GrantId, Environment, NotAfter)` | Moves the end later; the environment is given the grant as it should now be and applies its policy again |
| `NarrowGrant(GrantId, Environment, Capabilities[])` | Replaces the capabilities with a subset (name and target must stay inside what was granted) |
| `RevokeGrant(GrantId, Environment, WriteOnly, Reason, HolderEnded)` | Revokes the whole grant, or only its write capabilities. The environment deletes the resource. `HolderEnded` records that the session or journey ended. The revocation is recorded even when the environment is away; it is applied when its tunnel returns |
| `RunInGrant(GrantId, Environment, Operation, Target, Payload, Session)` | Runs a typed operation under the grant. `Payload` is the operation's request as JSON text (`describe` gives its schema); an empty `Target` is worked out from it (`ControlRoomTargets`). Returns `Succeeded`, `ErrorCode` and the JSON `Answer`, already redacted and bounded by the environment |
| `OpenChannel(GrantId, Environment, Tool, Target, Write, Command, Session)` | Opens an interactive tool session (`kubectl`, `chronicle`, `mongosh`, `exec`, `logs`). Returns `ChannelId` |
| `WriteToChannel(ChannelId, Data)`, `ResizeChannel(ChannelId, Rows, Columns)`, `CloseChannel(ChannelId)` | Drive a channel. A channel belongs to the person who opened it |

`Actor` and the caller's own subject travel as `Actor` and `OnBehalfOf` on every request; `Session` is the session id.

### Queries

| Query | Returns |
| --- | --- |
| `ControlRoomGrantView.ActiveGrants(environment?)` (live) | Per grant: environment, holder, agent, capabilities, issued by, since, ends, last used, state, who revoked it |
| `ControlRoomGrantAccess.ForGrant(grantId)` | The newest 200 entries of the grant's access history: time, person, agent, session, operation, target, outcome, answer size |
| `ControlRoomCapabilityCatalogue.Offered(environment)` | The environment's `describe`: `Available`, `Revision`, `Read`, `Write`, `Reach`. `Available=false` means an environment on revision 1 (or not connected): hide every agent feature for it |
| `ControlRoomChannelOutput.OnChannel(channelId)` (live) | The output of a channel, as it arrives, for the person who opened it |

### Events

`ControlRoomGrantIssued`, `ControlRoomGrantRefused`, `ControlRoomGrantExtended`, `ControlRoomGrantNarrowed`, `ControlRoomGrantRevoked` (with `Scope` `all` or `write`, and `RevokedBy` `plane`, `environment`, `holder` or `expiry`) and `ControlRoomAccessAudited` for every request the plane sends under a grant, refusals included.

### ControlRoomGrant mirror

The environment is the source of truth. It reports every state change of a grant up the tunnel (`GrantState` frame) and sends the whole set when the tunnel opens. `ControlRoomGrantMirror` records what it hears: a grant deleted with kubectl becomes `ControlRoomGrantRevoked(RevokedBy: environment)`, an expired one `expiry`, and a grant the plane holds as active that is missing from the environment's set is revoked as `environment`. The plane never ends a grant on its own authority except by `RevokeGrant`.

## Two identities and the audit

A request and a grant carry the person (`OnBehalfOf`/`Subject`), the agent (`Actor`) and the `Session`. The environment writes a structured audit record for **every** request, refused ones included, as a Kubernetes Event on the grant: time, person, agent, session, capability, target, outcome and the answer's size, truncation and redaction counts. Person and agent ids are recorded as opaque ids. The plane appends `ControlRoomAccessAudited` for each request it sends.

## Bounded, redacted answers

Before an answer leaves the environment it passes through redaction (`ControlRoomRedactor`): connection strings with credentials, bearer tokens, keys and secret-like values are masked, and so are the fields Chronicle marks as personal data unless the grant's limits say otherwise. Every answer states how many values it masked and whether it was truncated, and has a byte cap and page size well below the host's 4 MiB limit (`ControlRoomBounds`).

## Streams

Interactive work uses frames beyond request and response: `Open` / `Opened` for a channel, `Data` (stdin, stdout, stderr) with a `Channel` field, and `Resize`. Revoking a grant or its expiry closes its open channels with `channel-closed`. Limits per grant cap concurrent requests and bandwidth.

## Migrating from `allowedOperations`

Existing control rooms keep working: the six operation names map to capabilities, and an old request without a `GrantId` is still run under its own one-request grant when its operation is in `allowedOperations`. A consumer moves to grants by issuing one for the session and sending proofs that name it.

## What this revision implements

Implemented and specified: the contract and revision, the capability catalogue, grants as resources with policy, admission, proofs, replay memory in the grant's status, revocation from every side with the mirror, the audit, redaction and bounds, `describe`, the typed reads `pods.list`, `pods.logs` and `k8s.events`, the grant operations, the channel frames and their plumbing in the tunnel, the Chronicle verb classification and the MongoDB write limits that tool pods apply, and the whole plane API above.

Not implemented yet, and therefore **not listed by `describe`**: the tool pod runner (`kubectl`, Chronicle CLI, `mongosh`, `pods.exec` channels with credentials minted from the grant; the operator reports `IControlRoomToolRunner.Available = false`), and the typed operations of the other resources in the catalogue (Performance, Production, Understudy, restore and rehearsal, vault, certificates, watchdog, rollback and set-image). A consumer must treat the catalogue as what the environment *could* offer and `describe` as what it does.
