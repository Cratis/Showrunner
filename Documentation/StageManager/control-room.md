# Connect to a control plane with a ControlRoom

A `ControlRoom` is how an environment lets a control plane such as Cratis Direct see whether it is running and ask it to do things, without opening anything. Stage Manager connects **out** to the control plane and keeps one connection open. The control plane sends typed requests down it and Stage Manager answers them. No Service, ingress or port is created for it.

The control plane side is [Control room](../ControlRoom/index.md).

Control rooms are off until you turn them on with `controlRooms.enabled: true` in the chart (the setting `ControlRooms__Enabled`). While it is off the operator enrolls nothing and opens no connection, and a `ControlRoom` resource only says so in its status. The chart also leaves out the rights that only a control room uses, such as deleting pods and running commands in them. Turning control rooms on adds those rights in every managed namespace.

## What it needs

- Optionally the address of the control plane's tunnel (`spec.endpoint`, `https` only). Without it the operator connects to the address the enrollment code carries.
- An enrollment code in a Secret (`spec.enrollmentSecretName`, key `code`). One code enrolls the whole environment: it carries the certificate authority that issues Stage Manager's certificate, so the control room and the Chronicle kernel trust the same root. A control room redeems its part once and the operator removes the code from the Secret.
- The operations the control plane may run (`spec.allowedOperations`). Empty allows none.
- The namespaces it may act in (`spec.namespaces`). Empty means the namespace of the resource. A control room declared in the operator's own namespace may name any managed namespace. One declared anywhere else acts in its own namespace only, because it acts with the operator's rights: set `controlRooms.crossNamespace: true` in the chart to let it name others, and only where everybody who can create a `ControlRoom` in a managed namespace may act in all of them.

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
3. **Answers.** A request is run only when the operation is known, `spec.allowedOperations` lists it, the grant is signed by the control plane's tunnel certificate for exactly this request, this environment and this payload, and what it acts on is in a namespace the control room may act in (`spec.namespaces`, or the namespace of the resource). The names of a namespace, a deployment and a CronJob must be names the cluster accepts. Anything else is answered with a stable error and changes nothing. A grant is good for one delivery and for minutes: a request id that was already run is refused, and so is a grant that is good for longer than ten minutes. Every request is logged with an opaque id of the person it was run for, never the name.

A control room whose spec is not valid gets no tunnel and runs nothing, and says why in `SpecValid`.

**Which control plane.** The code names the authority the environment will trust and obey. When `spec.endpoint` is set, or the application that wrote the code wrote the address it trusts beside it (the key `tunnel` of the enrollment Secret, which the Box Office connection page writes), a code for another address is not redeemed and the `Enrolled` condition says `UnexpectedAuthority`.

**Enrolling again.** Put a new code in the enrollment Secret. A code that is not the one the held certificate came from is redeemed and replaces what is held, so an environment that was revoked and given a new code connects again without anything being deleted by hand. When the new code is not accepted, what is held stays.

| Operation | What it does |
| --- | --- |
| `status` | Reports the version and whether each deployment and stateful set in the allowed namespaces has all its replicas ready. |
| `restart-deployment` | Restarts one deployment with a rolling restart. |
| `scale-deployment` | Sets the replicas of one deployment, from 0 to 20. The replicas are part of what the grant is signed for. |
| `delete-evicted-pods` | Deletes the pods of one namespace that the kubelet evicted (phase Failed, reason Evicted). No other pod is touched. |
| `run-job` | Starts one run of a CronJob that carries the label `showrunner.cratis.io/remedy: "true"`. The Job is named after the request, so a repeat starts no second one. |
| `metrics` | Reports the CPU and memory the pods of the allowed namespaces use, from the cluster's metrics API: at most 200 pods, the heaviest by CPU first, with a flag when it cut the list. A cluster without a metrics API answers `available: false`. |

### Remedies a product ships

A product that wants a problem fixed automatically declares the fix as a CronJob. It keeps the CronJob suspended and labels it as a remedy:

```yaml
apiVersion: batch/v1
kind: CronJob
metadata:
  name: restart-ingest
  namespace: shop
  labels:
    showrunner.cratis.io/remedy: "true"
spec:
  schedule: "0 0 1 1 *"
  suspend: true
  jobTemplate:
    spec:
      template:
        spec:
          restartPolicy: Never
          containers:
            - name: fix
              image: ghcr.io/example/shop-remedies:1.2.0
```

The control plane asks for `run-job` with the namespace and the name. The operator creates one Job from the template, owned by the CronJob, and labelled `showrunner.cratis.io/remedy-of`. The operator does not know what the fix does and runs no command of its own: the product's image does the work, so the product decides what is safe. Direct holds the policy that says which finding starts which remedy, how often, and when to give up and tell a person.

## Capabilities, policy and grants

Beyond the six operations above, an environment can give a holder, such as an agent session, **read and write access under a grant**. The owner of the environment decides what may be granted and owns every grant.

**Policy: `spec.capabilities`.** Per capability (or a family such as `chronicle.*`) the owner says whether it may be granted, to which holders (`session`, `journey`, `person`), for how long (`maximumMinutes`, and whether it may last `withHolder`), and whether a second person must approve (`approval`). The most specific rule wins, and a capability no rule names is not offered. `spec.maximumActiveGrants` caps the grants active at once and `spec.agentSessions: false` turns agent sessions off.

```yaml
spec:
  allowedOperations: [status]          # still works: each name is offered as the capability it became (env.status)
  capabilities:
    - capability: "pods.*"
      holders: [session, person]
      maximumMinutes: 480
    - capability: "k8s.restart"
      holders: [person]
      maximumMinutes: 30
      approval: true
  maximumActiveGrants: 20
```

**Grants are resources.** The control plane signs a grant once and the operator stores it as a `ControlRoomGrant` in the namespace of the control room, only after the policy accepts it. The owner lists them with `kubectl get controlroomgrants` and revokes one with `kubectl delete controlroomgrant <name>`. Revoking takes effect at once, whether it comes from the control plane, from kubectl, from expiry or from the holder ending: new requests are refused, running ones are cancelled and open channels are closed. The control plane is told about every change, and is sent the whole set again after a reconnect, so it never holds a grant the environment has dropped. Seen proof ids are kept in the grant's status, so a proof is good for one delivery across an operator restart.

**Every request is audited.** Each request, reads and refusals included, leaves a Kubernetes Event on its grant with the person and the agent (as opaque ids), the session, the operation, the outcome, and the size, truncation and redaction counts of the answer.

**Answers are bounded and redacted.** Logs and events pass through redaction (connection strings, bearer tokens, keys, secret-like values) and a byte cap before they leave.

**Discovery.** The `describe` operation returns what the environment offers, split into read and write, with JSON Schemas, and what a holder can reach. See [Grants, capabilities and the tunnel contract](../ControlRoom/grants-and-capabilities.md) for the capability catalogue, the error codes and the contract revision.

| Operation | Capability | What it does |
| --- | --- | --- |
| `describe` | none | Reports what the environment offers. |
| `pods.list` | `pods.list` | Lists pods, a page at a time. |
| `pods.logs` | `pods.logs` | Reads the end of a pod's log, redacted, at most 256 KiB. |
| `k8s.events` | `k8s.events` | Lists the events of a namespace, redacted, a page at a time. |
| `grants.list`, `grants.revoke` | `grants.list`, `grants.revoke` | Lists the grants, and revokes one (a holder revokes only its own). |

Capabilities that need real tools in a tool pod (`k8s.read`, `k8s.write`, `chronicle.*`, `mongo.*`, `pods.exec`) are offered only by an operator that can start tool pods. This operator reports that it cannot, so `describe` does not list them.

## Status

`status.conditions` has `SpecValid`, `Enrolled` and `Connected`; `status.identity` and `status.certificateNotAfter` say what the environment holds. A control room with no code, a spent code or an unreachable authority says so in the `Enrolled` condition.

## What the operator may do for it

The chart grants it the `controlrooms` and `controlroomgrants` resources beside the rights the operator already has in the managed namespaces, which the control room uses: reading and writing Secrets, listing deployments, stateful sets and pods, updating a deployment, deleting pods and creating Jobs. A control room never uses more of them than `spec.allowedOperations` and its namespaces allow.

The operator writes the certificate Secret only when it does not exist yet or already belongs to that control room: naming an existing Secret of something else in `spec.certificateSecretName` fails instead of overwriting it. From the enrollment Secret it removes the code and nothing else.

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
- The authority answers redemption and renewal on the same routes Chronicle's federation authority does, so a control room redeems a code the same way whichever one handed it out. A code is spent once, and a request that is not valid does not spend it. The keys of the authority and of the request must both be ECDSA, which is what `ControlRoomCertificateAuthority.CreateAuthority` and Stage Manager make.
- A renewal is refused once the identity is no longer allowed to open a tunnel, so revoking an enrollment ends both.
- `ControlRoomEnrollmentClient` keeps the key of an attempt the authority has not answered in memory, so that asking again uses the same key. A key older than 7 days is removed the next time the client is used, not by a timer, so an idle client keeps it until then. A client keeps at most 256 of these keys. When it needs room for another, it removes the oldest, and that attempt gets a new key if it is made again.

## Contract

The protocol is the gRPC service `IControlRoomTunnel` in `Cratis.Showrunner.ControlRoom`, and it is versioned with that package. The contract has a revision (`ControlRoomContract.Revision`, now 2), which the operator states in its hello and in `describe`; an operator on revision 1 answers the new operations with `unknown-operation`. See [Grants, capabilities and the tunnel contract](../ControlRoom/grants-and-capabilities.md). The specifications of the package, which check the frames, the grants and the enrollment wire shapes, are its conformance vectors.

## Declare it from Pulumi

`Cratis.Showrunner.StageManager.Pulumi` has a `ControlRoom` component that declares the resource, the empty Secret the code is written to (what is written there later is left alone) and, when `EnrollmentWriter` names the application's service account, the right for that account to get, patch and update that one Secret and nothing else.

```csharp
_ = new ControlRoom("direct", new ControlRoomArgs
{
    Namespace = "my-product",
    EnrollmentWriter = "my-product",
});
```

The Box Office connection page writes the code to that Secret by default, so the product only has to declare this.

`Endpoint` is optional. The enrollment code carries the address of the authority that issued it and the operator connects there; set `Endpoint` (and `spec.endpoint`) only to require a particular address.
