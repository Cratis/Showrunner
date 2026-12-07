---
description: "Stagedoor is the single trust authority Direct uses to reach customer-run solutions without connecting in, covering identity, connection and revocation."
---

# Stagedoor: one trust authority for everything Direct operates

Status: proposed. This note is the plan the work follows; it changes as the work teaches us.

## Why

Cratis Direct operates solutions built on the Cratis stack. A solution runs in the customer's environment and must be
reachable by Direct without Direct ever connecting in. Today the only trust mechanism is Chronicle's hosted federation,
which is part of the event store. That ties a platform concern (who is this environment, may it connect, revoke it) to
one component, and leaves every other thing Direct wants to federate (the backup tunnel, later telemetry or
configuration) without an identity.

Stagedoor is that platform concern, on its own: **the door the crew pass through with a credential.**

## Principles

1. **Direct is the authority.** When Chronicle is operated by Direct, Direct issues, renews and revokes every identity.
2. **Chronicle works alone.** Chronicle never depends on Stagedoor and its client APIs do not change. Without Direct
   it keeps its own hosted federation and pinned grants exactly as today.
3. **Everything connects outbound.** The customer environment dials Direct. Direct never opens a connection into it.
4. **One identity per thing.** The subject of an identity is the Guid of the customer environment in Direct, never a
   name. An identity is `spiffe://<trust-domain>/customer/<guid>/<role>/default` where the role is `kernel` or
   `stage-manager`. It is the shape Chronicle already reads for its own kernels.
5. **One enrollment code to the person.** They paste one string. It is a bundle of one code per role, each tagged with
   its kind. The setup page redeems the parts it has a handler for and says what it skipped.
6. **Secrets stay out of events and read models.** The root key is wrapped with a key-encryption key kept outside the
   database. Private keys of components never leave the component.

## Parts

| Part | Where | Responsibility |
| --- | --- | --- |
| Stagedoor.Authority | Showrunner | Root, enrollment codes, issuing, renewal, revocation, registry. Persistence behind ports. |
| Stagedoor.Client | Showrunner | Generates a key locally, checks the root fingerprint in the code, redeems, renews, keeps the identity. A library and a small agent. |
| Stagedoor.Verifier | Showrunner | ASP.NET / gRPC component: validates a client certificate against the root, reads the identity, checks revocation. |
| Environments | Direct | Customer environment (Guid), what it runs, status of each link, mapping of event stores to products, minting of the bundle code. |
| Gateway | Direct | Terminates the mTLS tunnel, maps the identity to an environment, asks for files, streams them to the browser. |
| Tunnel client | Showrunner (StageManager) | Dials the gateway, keeps the stream open, answers requests with the bytes of a backup. |
| Setup page | Showrunner (Box Office) | Redeems the bundle. Generic over the kinds of parts. |

Stagedoor knows nothing about Chronicle. Its stores are ports. Direct supplies an adapter that keeps its state as
events in Direct's own event store.

## What Chronicle needs

Chronicle's outbound-only mode (the customer kernel dials, and serves its outbox over the dialed connection) uses the
enrollment-installed identity and the authority root that came with it, and the listening kernel admits a peer only
when the peer chains to its own hosted authority and appears in its own registry (`FederationPeerAdmission`,
`FederationEnrolledIdentities`, `FederationDialClientFactory`). Making Direct the authority therefore needs the
kernel to accept an identity and a trust root it did not issue.

This is configuration, not API:

- `Federation:Dial` gets an identity and a trust root from files (a PKCS#12 identity, a root certificate). The files
  are re-read when they change, as the kernel already does for the client certificates of bindings.
- A listening kernel can admit peers that chain to a trust root from a file and whose identity names its trust
  domain. Revocation is short lifetimes plus refusing renewal.
- Nothing changes when neither is configured. No contract, no client API, no behavior of an unconfigured kernel.

The seams are the internal `IFederationPeerAdmission` and `IFederationEnrolledIdentities`; both stay internal.

## The enrollment, end to end

1. An administrator adds a customer environment in Direct and ticks what it runs (Stage Manager or not).
2. Direct asks Stagedoor for one enrollment per role and shows the bundle once.
3. The customer administrator pastes it on the setup page (`/.cratis/showrunner/direct`).
4. The page redeems each part through the matching handler: the kernel part through the Stagedoor client that writes
   the identity and root where the kernel reads them, the Stage Manager part into a Secret the operator reads. A part
   with no handler is skipped and reported.
5. The kernel dials Direct with its identity (events), and Stage Manager dials the gateway (files).
6. Renewal happens before half of the lifetime. A revoked environment fails to renew and falls off.

## Phases

1. This note, and the Stagedoor library: authority, client, verifier, in-memory adapters, specs for issuing, renewal,
   revocation, expiry and every refusal.
2. The Chronicle patch: file-based identity and trust root for dial and for admission. A decision record in Chronicle.
3. Direct: environments, bundle, the Stagedoor persistence adapter, the gateway.
4. Stage Manager: enrollment handler, tunnel client, replacing the single-use upload.
5. Operations: the connection card and the real backups table on the Backups and keys page. Download only; restore is
   out of scope.
6. Cutover: enroll Cratis's own Chronicle and then Fossekall as ordinary environments. Fossekall's old link is
   dropped and made again. The old hosted authority is switched off last.

## Open points

- The exact identity format and how a gateway asks for revocation (short lifetimes only, or also a list).
- Whether the kernel's file-based identity is best renewed by the Stagedoor agent next to it or by Stage Manager.
- Whether the bundle format needs a version byte now. It does: `sd1.` followed by the tagged parts.
