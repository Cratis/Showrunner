---
title: Host a control plane
description: Add the control room control plane to an Arc application, keep its certificate authority, mount the tunnel and enrollment endpoints and decide who may operate.
---

## Add it

Reference `Cratis.Showrunner.ControlRoom.Plane` next to `AddCratis`. Arc and Chronicle discover its commands, queries, read models, events and reactor from the assembly.

```csharp
builder.AddCratis();
builder.Services.AddControlRoomPlane(plane => plane.Endpoint = "https://tunnel.example.com");

builder.Services.AddArcAuthorizationPolicy<OperatorsOnly>(ControlRoomPlane.Policy);

var app = builder.Build();
app.MapControlRoomPlane();
```

`ControlRoomPlane.Policy` guards every command and query. Register it with your own rule for who may operate; without it nothing is allowed.

## Serve the tunnel

The tunnel needs a TLS 1.3 connection that asks for the client's certificate, so the process must terminate TLS itself, and an ingress in front of it must pass TLS **through**. Listen on a port of its own:

```csharp
builder.WebHost.ConfigureKestrel((context, kestrel) =>
    kestrel.ListenControlRoomTunnel(8443, kestrel.ApplicationServices));
```

The server certificate is issued from the authority for the host of `Endpoint`, and it is issued again when less than thirty days are left. Run one replica of the control plane: tunnels are held in the process that accepted them, and a connected environment that sees the server certificate change reconnects.

## Where its facts live

An environment redeeming its code or opening its tunnel has no tenant, so the control plane keeps its facts in one event store: the host's own by default. A host with tenants registers an `IControlRoomEventStores` that answers with the namespace its operators work in, and the commands and queries of the people operating then run there too.

## The certificate authority

The authority is made the first time it is needed and kept, with its private key, in an `IControlRoomKeyStore`, so that every process and every restart answers with the same one. Two stores come with it:

| Store | When | How |
| --- | --- | --- |
| Kubernetes Secret (`kubernetes.io/tls`, keys `tls.crt` and `tls.key`) | The default in a cluster | The pod's service account needs `get` and `create` on that Secret; it is created once, by whichever process is first |
| Folder | A volume that persists, or development | Set `AuthorityDirectory` |

Set `AuthorityName` and `AuthorityNamespace` to choose the Secret. Replace `IControlRoomKeyStore` to keep it somewhere else. Treat the Secret as the root of trust of every environment: losing it means enrolling every environment again, and anybody who reads it can impersonate the control plane.

## Enroll an environment

`CreateEnrollment` makes the code. The environment is a lowercase label, which is also its identity in its certificate, and the result is a bundle to paste where the environment is connected. It is shown once; only a hash of its secret is kept; it can be redeemed once, and it expires after `EnrollmentLifetime` (one day).

A host that creates connections itself asks `ControlRoomEnrollmentIssuer` for a bundle with the Chronicle kernel's code in it, so that one paste enrolls both:

```csharp
var issued = await issuer.Issue("fossekall", "Fossekall", kernelCode, cancellationToken);
// issued.Bundle is what the person pastes.
```

`RevokeEnvironment` closes the environment's tunnel at once, refuses it from then on and stops renewing its certificate. Enrolling it again is a new `CreateEnrollment` after the revocation.

## What the control plane can ask

`ControlRoomWorkloadView.Of` asks an environment which workloads it runs and whether they are ready, and `RestartWorkload` restarts one deployment. Both send the signed-in person's subject, which the environment hashes before it records it. The environment answers only operations its `ControlRoom` allows, in namespaces it manages, and a restart is recorded with what the environment answered whichever way it went.

## Options

| Option | Default | Meaning |
| --- | --- | --- |
| `Endpoint` | none | The public https address environments reach the control plane at |
| `EnrollmentLifetime` | 1 day | How long a code can be redeemed |
| `CertificateLifetime` | 1 day | How long an environment's certificate lives before it renews it |
| `AuthorityLifetime` | 10 years | How long the authority is valid |
| `ServerCertificateLifetime` | 1 year | The tunnel's server certificate |
| `AuthorityName` | `control-room-authority` | The Secret, or the folder, the authority is kept in |
| `AuthorityNamespace` | the pod's | The namespace of the Secret |
| `AuthorityDirectory` | none | Keeps the authority in files in this folder instead |
