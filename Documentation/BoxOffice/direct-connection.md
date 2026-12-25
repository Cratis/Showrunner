# The Direct connection page

A product that Box Office manages needs a link to its Chronicle. The Direct connection page is a one-time setup page where an administrator pastes one **enrollment code** and the product links itself. It is **off by default**: while it is off, `/.cratis/showrunner/direct` does not exist and answers not found.

## Turn it on

```csharp
builder.AddBoxOfficeProduct(options =>
{
    options.Direct.Enabled = true;
    options.Direct.Administrators = ["1001"];
    options.Direct.ExpectedEndpointHost = "chronicle.example.com";
});

```

`AddBoxOfficeProduct` registers `ChronicleDirectEnrollment`, the production `IDirectEnrollment`, which redeems the code through `IChronicleClient.Federation`. It is only built when the page or the configured code needs it, so a product that leaves `Direct.Enabled` off never touches Chronicle's federation API. Register your own `IDirectEnrollment` before `AddBoxOfficeProduct` to replace it.

| Option | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `false` | The page, and redemption from configuration, exist. |
| `Path` | `/.cratis/showrunner/direct` | The page's path. |
| `Administrators` | empty | The subjects, as AuthProxy presents them, who may use the page. Empty means nobody; the first person to arrive never becomes the administrator. |
| `RequireVerifiedIdentity` | `false` | Takes the person from the application's own authentication (its default scheme) and never from the header. Turn it on wherever the application verifies forwarded identity, as an application run by Stage Manager with a signed hop does: a caller that reaches the application around the proxy can then not name itself an administrator. |
| `ExpectedEndpointHost` | empty | The one host the product may link to. A manually typed endpoint is accepted only when this is set and the endpoint is HTTPS on this host. |
| `AllowReenrollment` | `false` | The page may open again, but only when the link is also unrecoverable. |
| `LinkEndpoint` | empty | The address of the link, such as `https://link.cratis.direct`. When set, the code must carry that host and the page does not ask for it. When empty the page offers an optional field whose placeholder is Cratis Direct's address; left empty it uses the address the code carries. |
| `TunnelEndpoint` | empty | The address of the control plane's tunnel, such as `https://tunnel.cratis.direct`. When set, the code of a bundle's control room must be for that address and the page does not ask for it. When empty the page offers an optional field, with the same placeholder behavior. Set it whenever the link is pinned: see [One code for the kernel and the control room](#one-code-for-the-kernel-and-the-control-room). |
| `EnrollmentCode` | empty | A code to redeem at startup without the page. Supply it from a secret store or the environment. |
| `MaximumAttempts` / `AttemptWindow` | 5 / 15 minutes | How many attempts the page and the configured code may make together. |

Redeeming needs Chronicle prerequisites; see [What Chronicle needs](#what-chronicle-needs).

## Three factors

1. The request comes through AuthProxy with an authenticated principal (`x-ms-client-principal-id`). Without one the page answers `401`. The header is trusted as the proxy sets it, so the application must be reachable through the proxy only; where it is not, turn on `RequireVerifiedIdentity`.
2. The principal is in `Administrators`. Otherwise it answers `403`.
3. The enrollment code, which carries the endpoint, the fingerprint of the certificate authority and a secret.

The form post is protected against cross-site forgery with a token bound to the person and the time the page was shown, valid for one hour, and a post marked cross-site by the browser is refused. The token needs no cookie, so a browser that withholds cookies after the sign-in redirect can still post the form. A post whose form has expired gets the form again with a message, and nothing is redeemed.

Every answer is a page that says what happened, including a refusal. While the code is being redeemed the page disables *Connect* and says it is connecting; its one script is allowed by hash in the page's content security policy. A refused post is logged with its reason. Messages are constant: they never repeat the code, the endpoint or what a server answered, and neither is logged. There is no way to point the product at an arbitrary endpoint.

## What happens to the link

| Stage | The page |
| --- | --- |
| Not configured | Open; asks for the code. |
| Redeemed | The credentials are stored, but the first exchange has not succeeded. The page stays open, shows the reason and offers *Try again*, which reuses the stored credentials and needs no second code. |
| Closed | The first exchange succeeded. The page answers not found for good. |

The state is recorded as events (`DirectLinkRedeemed`, `DirectLinkVerified`, `DirectLinkReopened`) in the product's own event store, so a closed page stays closed across restarts. With `AllowReenrollment` on, a closed or redeemed link whose exchange reports `Unrecoverable` opens the page again. A link counts as unrecoverable when the kernel holds no usable certificate, and also when Cratis Direct refuses the link, as it does after the enrollment was revoked. A new enrollment code replaces the certificate the kernel holds; a code that is refused leaves it as it was.

## Without the page

Set `Direct.EnrollmentCode` (from the environment or a secret) and the product redeems it once at startup through the same state machine. Starting again with the same code is harmless: once the link is closed nothing is redeemed.

## What Chronicle needs

The code is redeemed on the Chronicle kernel the product is connected to, not by the product itself: the kernel keeps the certificate it is issued, renews it and dials the authority. This page needs a Chronicle kernel of 19.263.1 or later (the NuGet packages do not upgrade a kernel that is deployed separately); 19.164.0 first has `IChronicleClient.Federation` and the connection state in the enrollment status, and a kernel with hosted federation.

**The application's Chronicle principal must be allowed to redeem.** Redeeming a code and reading the enrollment status are decided by the kernel capability `chronicle.federation.enroll`. Either:

- the principal the product connects to Chronicle with is an administrator, or
- its client id is listed in the kernel setting `Federation:Enrollment:Applications`, which grants it this one capability and nothing else (it cannot create or revoke enrollments). A change takes effect when the kernel restarts. The Stage Manager lists the product's client for every production it runs, including one with no federation yet, because this page is how a production becomes federated:

```json
{
  "Chronicle": {
    "Federation": {
      "Enrollment": {
        "Applications": [ "my-product" ]
      }
    }
  }
}
```

A Chronicle that the Stage Manager operator runs as a `Production` with federation turned on lists the client the application connects as, so nothing needs setting there. Without the listing the kernel refuses, and the page can only say that the code was not accepted. Look at the product's log, which then names the cause as a refused redemption.

**Providing the code to the kernel instead.** The kernel can redeem a code without the product: put the code in a file and set `Federation:Enrollment:CodePath` to it. A kernel that is not enrolled redeems it at startup and deletes the file. When the product then asks, the kernel is already enrolled and the product reports the link as redeemed without using a code.

**Connecting after the code is accepted.** The page tells the kernel which event store the link feeds right after it redeems the code, with the product's own event store and the first of Box Office's operator stores (`Direct` unless you changed it) as the source Direct's events arrive as. It does the same when a later attempt finds the kernel enrolled already, so a kernel enrolled before this existed connects on the next attempt. The kernel starts dialing without a restart and keeps the setting across restarts. Nothing has to be configured on the kernel for this, and a kernel that is configured with `Federation:Dial` keeps its own settings. A kernel that cannot be told, such as an older one, is logged and left as it is; configure it as below.

**Dial-only mode.** To make the product's kernel the dialing side of the link, so that it opens no listener and needs no open port, leave `Federation:Enabled` off and set `Federation:Dial`:

```json
{
  "Chronicle": {
    "Federation": {
      "Dial": {
        "Enabled": true,
        "EventStore": "customer",
        "Namespace": "Default",
        "LogicalSource": "hosted"
      }
    }
  }
}
```

`Dial:EventStore` and `Dial:Namespace` name the local event store whose inbox receives the authority's events. The kernel trusts the authority root that came with the code and keeps the connection up through renewals. The other kernel settings of enrollment (`Federation:Enrollment:AllowedHosts`, `AllowRestrictedAddresses`) are in Chronicle's federation documentation.

### What the adapter can and cannot tell

- **One answer for every failure.** The kernel answers every failure to redeem the same way, whether the code is wrong, expired or used, or the authority is unreachable, wrong or refusing. The adapter reports `Unreachable` only when the Chronicle kernel itself cannot be reached, and `Refused` for any answer from it.
- **A typed endpoint cannot replace the code's.** The Chronicle API takes only the code, so the kernel connects to the endpoint the code carries. A typed endpoint is accepted only if it names the same authority as the code, and a code whose endpoint cannot be read is refused when a host is pinned. The pinned host is checked before the kernel connects.
- **An enrolled kernel is a redeemed link.** If the kernel already holds a certificate that has not expired, the adapter reports `Redeemed` with the kernel's endpoint and leaves the code unspent. An expired enrollment is redeemed again with the new code.
- **"First exchange succeeded" is the kernel's connection state.** `Verify` reads `FederationEnrollmentStatus` and reports `Healthy` only when `Connected` is true and `LastExchange` has a time, which the kernel sets only after a successful exchange. A kernel that is not enrolled or whose certificate has expired is `Unrecoverable`, because only a new enrollment restores it. A status that cannot be read, or an enrolled kernel that is not connected, is `Unreachable`, so the page stays open and a retry needs no new code. A kernel that has never exchanged is given `ConnectionPatience` (ten seconds by default) to make its first exchange after enrollment, because it dials only then; one that exchanged before and has lost the connection is reported at once. The kernel's `LastError` is scrubbed of secrets by the kernel and is written to the log only, truncated; the page shows its own fixed message and never the kernel's text.
- **The product's event store is not derived from the code.** The code and the status carry the endpoint and the identity, not an event store name. `GuestListOptions.OperatorStores` and the kernel's `Dial:EventStore` stay settings.

## One code for the kernel and the control room

The code a person pastes can be a bundle (it starts with `cro1.`) that carries the code of the Chronicle kernel and the code of the product's control room, so there is one enrollment to make and one to revoke. A plain Chronicle code still works and enrolls the kernel only. The page redeems the kernel's part with `IDirectEnrollment` and hands the control room's part to `IControlRoomRegistration`, an optional port: its `Register(enrollmentCode, tunnel)` keeps the code where the operator reads it and declares the `ControlRoom` resource, so [Stage Manager](../StageManager/control-room.md) enrolls it and opens the tunnel. The address that counts for a control room is the one inside its own code, because that is the authority the operator enrolls with and then obeys. The page decides about it before anything is spent:

| What is set | What the control room's code must be for |
| --- | --- |
| `TunnelEndpoint`, or a tunnel typed on the page | That address. Anything else refuses the whole attempt. |
| Only a pinned link (`ExpectedEndpointHost` or `LinkEndpoint`) | The pinned host. A control room elsewhere is left alone and logged, and the link to Chronicle is still made. |
| Nothing | Any address, and only when the bundle's Chronicle code was itself accepted: a bundle pasted over a link that already exists does not set up a control room. |

The address the bundle carries beside the code must agree with the code. The registration writes the address it accepted next to the code, and the operator redeems the code only there.

The default is `KubernetesControlRoomRegistration`: it writes the code to the Secret named by `Direct.ControlRoomEnrollmentSecret` (`direct-enrollment`) in the namespace the application runs in, with the application's own service account. Declare that Secret, the `ControlRoom` and the right to write it with the `ControlRoom` Pulumi component of `Cratis.Showrunner.StageManager.Pulumi` (`EnrollmentWriter` names the application's service account); a product needs nothing else. Register your own `IControlRoomRegistration` to keep the code somewhere else. Outside a cluster, or without that right, the part is left alone and logged. A control room that cannot be set up never undoes the link to Chronicle, and the code is never logged.

## The port

The product registers an `IDirectEnrollment`. It is the only place that talks to Chronicle, and `ChronicleDirectEnrollment` is the production implementation:

```csharp
public interface IDirectEnrollment
{
    Task<DirectRedemptionResult> Redeem(DirectEnrollmentRequest request, CancellationToken cancellationToken);
    Task<DirectLinkHealth> Verify(CancellationToken cancellationToken);
}
```

An implementation may also implement `IDirectEnrollmentVerifiesAfterRedeeming`, whose `VerifyAfterRedeeming` is used right after a code was redeemed so a refusal made to the replaced credentials is not held against the new ones. `Redeem` redeems the code through `IChronicleClient.Federation.Redeem`, refuses an endpoint that is not on `ExpectedHost`, and returns the endpoint of the enrollment. `Verify` reads `IChronicleClient.Federation.GetStatus` and reports `Healthy` (connected, with a last exchange), `Unreachable` (a retry may fix it) or `Unrecoverable`. Neither logs the code.
