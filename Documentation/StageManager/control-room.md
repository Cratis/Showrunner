# Connect to a control plane with a ControlRoom

A `ControlRoom` is how an environment lets a control plane such as Cratis Direct see whether it is running and ask it to do things, without opening anything. Stage Manager connects **out** to the control plane and keeps one connection open. The control plane sends typed requests down it and Stage Manager answers them. No Service, ingress or port is created for it.

## Enable ControlRoom in Stage Manager

Stage Manager does not activate `ControlRoom` resources by default. On install or upgrade, existing resources stay inactive until an operator administrator opts in. Creating or editing a `ControlRoom` cannot enable it.

Set `controlRoom.enabled: true` in the [operator chart values](./helm-values.md#operator) or pass `--set controlRoom.enabled=true` when you install or upgrade the chart. For an operator deployed without the chart, set `ControlRoom__Enabled=true` in its environment. The setting applies to all `ControlRoom` resources watched by this operator. While it is off, Stage Manager does not enroll, open tunnels or update ControlRoom status; previously reported status is left unchanged, so a room may still show `Connected`.

Certificates are not renewed while the setting is off. If a room's certificate expires in that time, enabling the setting again reports `CertificateExpired`, and the room needs a new enrollment code.

## What it needs

- The address of the control plane's tunnel (`spec.endpoint`, `https` only).
- An enrollment code in a Secret (`spec.enrollmentSecretName`, key `code`). One code enrolls the whole environment: it carries the certificate authority that issues Stage Manager's certificate, so the control room and the Chronicle kernel trust the same root. A control room redeems its part once and the operator removes the code from the Secret.
- The operations the control plane may run (`spec.allowedOperations`). Empty allows none.

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: ControlRoom
metadata:
  name: direct
  namespace: showrunner
spec:
  endpoint: https://tunnel.example.com
  enrollmentSecretName: direct-enrollment
  allowedOperations: [status, restart-deployment]
  namespaces: [shop]
```

## What it does

1. **Enrolls.** The operator makes its own key, sends a certificate request with the code to the authority the code names (pinned by its fingerprint) and stores the certificate in the Secret `<name>-tunnel` (or `spec.certificateSecretName`). The key never leaves the cluster. The certificate is renewed once half of its life has passed.
2. **Connects.** It opens one gRPC stream to the control plane with mutual TLS over TLS 1.3. It trusts only the authority it enrolled with, and reconnects with a growing pause when the connection closes.
3. **Answers.** A request is run only when the operation is known, `spec.allowedOperations` lists it, the grant is signed by the control plane's tunnel certificate for exactly this request, and what it acts on is in a namespace the control room may act in (`spec.namespaces`, or the namespace of the resource). Anything else is answered with a stable error and changes nothing. Every request is logged with the person it was run for.

| Operation | What it does |
| --- | --- |
| `status` | Reports the version and whether each deployment and stateful set in the allowed namespaces has all its replicas ready. |
| `restart-deployment` | Restarts one deployment with a rolling restart. |

## Status

`status.conditions` has `SpecValid`, `Enrolled` and `Connected`; `status.identity` and `status.certificateNotAfter` say what the environment holds. A control room with no code, a spent code or an unreachable authority says so in the `Enrolled` condition.

## What the operator may do for it

The chart grants it the `controlrooms` resources, reading and writing the Secrets named by the resource in the namespace of the resource, listing deployments and stateful sets in the managed namespaces, and updating a deployment's pod template to restart it. Nothing else.

## The control plane's end

A control plane hosts the other end with the `Cratis.Showrunner.ControlRoom.Host` package. It owns a certificate authority of its own, held outside any Chronicle kernel, and the code a control room redeems comes from it.

```csharp
builder.Services.AddControlRoomHost();
builder.Services.AddControlRoomEnrollment();
builder.Services.AddSingleton(ControlRoomAuthorityOptions.For("https://direct.example.com"));
// Your implementations of IControlRoomAuthority (the authority certificate, the tunnel's server certificate, and which identity is which environment, refusing a revoked one)
// and IControlRoomEnrollments (single-use codes and a record of what was issued).

app.MapControlRoomEnrollment();
app.MapControlRoomTunnel();
```

- `ControlRoomCertificateAuthority` creates the authority and issues the environments' client certificates and the tunnel's server certificate. The authority only signs leaf certificates.
- The authority answers redemption and renewal on the same routes Chronicle's federation authority does, so a control room redeems a code the same way whichever one handed it out. A code is spent once, and a request that is not valid does not spend it.
- A renewal is refused once the identity is no longer allowed to open a tunnel, so revoking an enrollment ends both.
