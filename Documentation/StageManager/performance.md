---
title: Run an application with a Performance
description: Deploy a Cratis application with a Stage Manager Performance, preparing environment secrets, Chronicle connections, AuthProxy and optional Ante onboarding.
---

A `Performance` is one application in one Cratis environment. It runs the application, its AuthProxy when the application has `authentication`, and its own Ante when the application has `onboarding`: exactly one Ante per Performance, not one per Chronicle or per Production.

Prepare the [environment and secrets](./environments-and-secrets.md) before using the manifest. The example names an environment ConfigMap and an existing Chronicle connection Secret; it does not create those inputs. A passphrase environment also needs the referenced passphrase Secret. For onboarding, prepare the legal ConfigMap with `terms.md` and `privacy.md`, and supply `ante.mongodb.server` in the environment.

The keys needed per provider kind are the ones AuthProxy's application contract requires: `tenantId`, `clientId` and `clientSecret` for `EntraId`; `authority`, `clientId` and `clientSecret` for `OpenId`; `clientId` and `clientSecret` for `GitHub`, `Google` and `Apple`. Each is addressed as `authentication.providers.<identity>.<key>`.

## Which Chronicle

Start with an existing Chronicle connection Secret named by `chronicle.connectionSecretRef`. It takes precedence over `productionRef`, as shown in the example below.

`productionRef` reads the connection Secret name from the Production's status, once the Production has written it; see [Run Chronicle with a Production](./production.md). Put the Performance in the namespace of its Production: the connection Secret is mounted from the Performance's own namespace. Either reference mounts the connection Secret into the workloads as a file; it is never copied.

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: Performance
metadata:
  name: crm
  namespace: apps
spec:
  # Either the Production whose Chronicle the application uses ...
  productionRef:
    name: ledger
  # ... or a connection Secret you already have. This takes precedence.
  chronicle:
    connectionSecretRef:
      name: chronicle-connection     # key defaults to connectionString
  application:
    image: registry.example.com/crm:1.0.0
    eventStores: [Crm]               # the first one is the store Ante observes
    sinks: [reporting]               # named sinks; needs productionRef
    graph: true                      # reads the Production's graph; needs productionRef
  environment:
    name: production
    configMapRef:
      name: crm-environment          # holds production.yaml, the environment file
    passphraseSecretRef:             # only for a passphrase environment
      name: crm-passphrase
  authProxy:
    enabled: true
    providers:
      - kind: EntraId
        identity: EntraId
      - kind: GitHub
        identity: GitHub
  onboarding:
    enabled: true
    signUp: CreateTenant
    personas: [Administrator, Member]
    legal:
      configMapRef:
        name: crm-legal              # terms.md and privacy.md
  ingress:
    enabled: true
    className: nginx
    hosts: [crm.example.com]
    tlsIssuer:
      name: letsencrypt              # a cert-manager ClusterIssuer
```

## Sinks

`application.sinks` lists the named sinks the application stores read models and graphs in. Each name must be configured by the Production named in `productionRef`, which maps it to MongoDB, PostgreSQL, SQL Server or Neo4j; see [Production storage and named sinks](./production.md). Names match without regard to case.

With a `productionRef`, the condition `SinksMapped` says whether the Production configures every sink the application uses. When it lacks one, the Performance is `Blocked`, nothing is applied, and the message names each missing sink. `application.sinks` needs `productionRef`. A published Stage application does not take it: its package declares its sinks in its manifest.

### Reading named sinks

Chronicle writes a read model to the sink its `[Sink("name")]` names. For the application's queries to read it from the same place, the operator binds each sink the application uses to Cratis Arc, which picks the sink from the same attribute:

- **MongoDB.** The key of the sink's `connectionSecretRef` is mounted as a file, `/run/secrets/sinks/<name>`, and `Cratis__MongoDB__Sinks__<name>__ServerFile` names it. The connection string is never an environment value. This needs the Cratis Arc release with [Cratis/Arc#3770](https://github.com/Cratis/Arc/issues/3770); an older Arc ignores the setting and reads those read models from its default database, where they are not.
- **PostgreSQL and SQL Server.** Cratis Arc cannot read a named SQL sink, so nothing is bound. The kernel still writes there, and queries over those read models would read the default storage instead. The condition `SinksReadable` is false, naming the sink, as a warning: the Performance still rolls out.
- **Neo4j.** Cratis.Arc.Neo4j reads one graph per application, so only the graph of the Production can be bound; a Neo4j sink on another server is named by `SinksReadable` as well.

The condition `SinksBound` says whether the MongoDB sinks are bound. Their Secrets are in the namespace of the Production, and a Performance mounts Secrets from its own namespace only: when one is not there, the Performance is `Blocked` with `SinksBound` false, naming the Secret, and nothing is copied across namespaces.

### Reading the graph

Set `application.graph: true`, or use a Neo4j sink with `graphRef: managed`, and the operator binds the graph of the Production to Cratis.Arc.Neo4j through its `Cratis:Neo4j` section:

| Variable | Value |
| --- | --- |
| `Cratis__Neo4j__Server` | The bolt address of a managed graph, as a plain value: it is not a secret. For an external graph it comes from the `server` key of `graph.credentialsSecretName` through a `secretKeyRef` |
| `Cratis__Neo4j__Password` | The `password` key of the graph's Secret, through a `secretKeyRef` |
| `Cratis__Neo4j__UserName` | The user Chronicle writes with |
| `Cratis__Neo4j__DatabaseMode`, `Cratis__Neo4j__DatabasePrefix` | `Single` on Community; `PerNamespace` and the prefix on Enterprise, as the kernel writes them |
| `Cratis__Neo4j__EventStore` | The first of `application.eventStores` |

Cratis.Arc.Neo4j takes its settings as values and has no file-based setting, so the password is a `secretKeyRef` environment variable: the Deployment names the Secret, never the value. The application reads with the credential Chronicle writes with; on Community there is only one user, and the condition `GraphBound` says so with the reason `SharedCredential`. `GraphBound` is false and the Performance `Blocked` when the Production has no graph or its Secret is not in the namespace of the Performance.

## What is created

For a Performance named `crm`:

| Resource | Name | Notes |
| --- | --- | --- |
| Deployment and Service | `crm-app` | The application. ClusterIP. Not created for a [gateway](#run-only-authproxy-in-front-of-a-service). With AuthProxy and [rehearsals](#rehearsals), it also serves HTTPS on port 8443 for AuthProxy alone; see [Signed forwarded identity](#signed-forwarded-identity) |
| Deployment and Service | `crm-authproxy` | When `authProxy.enabled`. ClusterIP |
| Deployment and Service | `crm-ante` | When `onboarding.enabled`. One replica, ClusterIP |
| Deployment and Service | `crm-identity` | When `identity.enabled`. One replica, ClusterIP, serving HTTPS on port 8443 for AuthProxy alone; see [Run a Cratis Identity](#run-a-cratis-identity) |
| NetworkPolicy | `crm-app` | For a published Stage application: only AuthProxy of the Performance may connect to the application |
| Ingress | `crm` | When `ingress.enabled`. Every host routes to AuthProxy and nothing else, with a certificate from cert-manager. `ingress.annotations` are added to it |
| Secrets | `crm-app-environment`, `crm-authproxy-environment`, `crm-ante-secrets`, `crm-signing-keys`, `crm-forwarded-identity` with rehearsals, and `crm-identity-keys` with `identity.enabled` | What is mounted into each workload, the generated keys, and what AuthProxy and the application share to sign forwarded identity |

AuthProxy is the only public entry point. The application and Ante are ClusterIP Services behind it.

Ante gets its own event store, `ante-<name>` by default, so two Performances on one Production never share one. Its MongoDB server comes from the environment key `ante.mongodb.server`.

## AuthProxy and Ante are optional

A Performance is only the application until you ask for more. Each part exists because its block is in the spec, and nothing else turns it on:

| Omit | What happens |
| --- | --- |
| `authProxy` (or `enabled: false`) | No AuthProxy runs. The application is reachable only inside the cluster, so `ingress` and `onboarding` are refused with a clear message: AuthProxy is the only public entry point and the place invitations are exchanged. |
| `onboarding` | No Ante runs. AuthProxy gets no invitation settings and routes nothing to `/_invite` or `/.well-known/ante`. The environment needs no `ante.mongodb.server`. |
| `identity` (or `enabled: false`) | No Cratis Identity runs. AuthProxy asks only the role authorities `authProxy.roleAuthorities` names. |
| `ingress` | No Ingress and no certificate. The workloads still run and can be reached by other workloads in the cluster. |

Every setting below is optional too. Leave one out and the operator writes nothing for it, so AuthProxy or Ante keeps its own default.

## Configure AuthProxy

The provider list says which providers exist; where their values come from is your choice. By default the client id and secret live in the [Cratis environment](./environments-and-secrets.md). Name a Kubernetes Secret with `credentialsSecretRef` and the operator reads the client id and the client secret from it instead, hands them to AuthProxy as mounted files and never puts them in a Deployment, the status or the log.

| Field | What it does |
| --- | --- |
| `authProxy.image`, `port`, `replicas`, `resources` | The container. `resources` takes `requests` and `limits` |
| `providers[].credentialsSecretRef` | `name`, and `clientIdKey` and `clientSecretKey` when the keys are not `clientId` and `clientSecret`. The environment then needs neither key |
| `providers[].scopes` | The scopes the provider is asked for, for example `read:user`, `user:email` and `read:org` for GitHub. They win over a `scopes` key in the environment |
| `tenancy.tenantId` | A fixed tenant for every request: a service that is not multi-tenant |
| `tenancy.tenantsEndpoint` | A URL that lists the tenants of the signed-in person. One tenant goes straight in, several are offered, none is refused. Give `tenantId` or `tenantsEndpoint`, not both |
| `tenancy.forwardedIdentity` | Signs the call to `tenantsEndpoint`, for an endpoint that verifies who asks, such as Cratis Identity's `/.cratis/access/{product}/tenants`. `keyId` (1 to 64 letters, digits, underscores or hyphens), `audience`, and `secret`: the Secret that holds 32 random bytes, standard base64 encoded, under `secret` unless `secret.key` says otherwise. Use a key of its own. The Secret is read when the pod starts, so restart AuthProxy after you change it. Not for an endpoint on the application, whose hop is signed already |
| `requiredClaims[]` | A `claim` and the values of which the caller needs one (`anyOf`). Every entry must be satisfied. With GitHub and the `read:org` scope, `urn:github:organization` and `urn:github:team` (`org/team`) restrict a service to a team |
| `bearerRoutes[]` | A path for callers that present an access token instead of signing in, such as an MCP client signed in through Cratis Identity. Each has a `pathPrefix` (for example `/mcp`), the `issuer` (an https address, exactly as the issuer signs it into every token), `audiences` of which a token must carry one, and optionally `tokenTypes` (default `at+jwt`), `tenantClaimType` (the claim that names the tenant, for example `tid`), `acceptWithoutIdentityVerification` (trust the issuer's identification instead of asking the application who the caller is) `resourceMetadataUrl` (where a refused client is pointed to find where to sign in) and `organizationsEndpoint` (a path on the application that lists the organizations a person belongs to and their default, so AuthProxy chooses the organization each request works in from the `X-Organization` header or the default, and one token works in every organization; needs AuthProxy 2.73 or later). AuthProxy validates the token before it forwards anything, and the application never reads the credential. Needs an AuthProxy image of 2.61 or later |
| `services[]` | A further service AuthProxy routes one path prefix to, next to the application, such as an OAuth authorization server (Cratis Identity) on the application's public origin. Each has a `name` (lower-case letters and digits, not `application`, `lobby`, `lobbyinvite` or `lobbykeys`), a `pathPrefix` (a rooted path of literal segments, such as `/connect/authorize`; the application keeps every other path), a `url` (the service's address in the cluster), optionally `anonymousPaths` (paths under the prefix served without a session, because clients call them, such as `/connect/token`), `passCallerAuthorizationPaths` (those of the `anonymousPaths` on which the caller's `Authorization` header is forwarded, because the service validates it itself) and `tenantless` (reached without choosing a tenant, for a service that signs the person in). Declare one entry per path. The application becomes the default service, so it keeps the plain catch-all routes. The hop to a service is not signed: keep the service reachable only from AuthProxy, with a network policy. A prefix may not cover `/.cratis`, `/signin-*`, `/api`, `/_invite` or `/.well-known/ante`. See AuthProxy's [authorization server on the application origin](https://github.com/Cratis/AuthProxy/blob/main/Documentation/configuration/authorization-server-on-the-application-origin.md) |
| `anonymousPaths[]` | Paths of the application served to callers that have no session, because the application checks a proof of its own on them: a signed link, a webhook, a ticket. Each is a rooted path of literal segments and covers everything under it, so name the narrowest one. AuthProxy forwards no identity, tenant or `Authorization` header on them, also not one the caller sent, and a path not listed stays behind the sign-in. This is how a path of the application is made public: never route it with an Ingress of your own past AuthProxy, which leaves the application to believe whatever identity headers a caller sends. May not cover `/.cratis`, `/signin-*`, `/lobby`, `/_invite` or `/.well-known/ante`. See AuthProxy's [public application surfaces](https://github.com/Cratis/AuthProxy/blob/main/Documentation/configuration/public-surfaces.md) |
| `passCallerAuthorizationPaths[]` | Those of the `anonymousPaths` on which AuthProxy forwards the `Authorization` header the caller sent, unchanged and unchecked, because the application validates the credential in it itself. Every identity and tenant header is still removed. Needs AuthProxy 3.9.0 or later |
| `roleAuthorities[]` | A service AuthProxy asks for the roles of the person who signed in, such as the role authority of the application's Cratis Identity. Each has a `name` (unique in the proxy), the `url` of the role endpoint (https, except a loopback address), and optionally `identityVerification` (`BestEffort`, the default, or `Required`), `timeout` (a time span such as `00:00:05`) and `forwardedIdentity` (signs the call, as for `tenancy.forwardedIdentity`, so the authority knows who asks). AuthProxy unions the roles with the ones the identity provider gave and forwards them with the rest of the identity. Needs AuthProxy 2.78.0 or later |
| `pages.configMapRef` | A ConfigMap of pages and assets, one file per key: `403.html`, `404.html`, `select-tenant.html`, `styles.css` and so on. It is mounted at `/mnt/pages` and AuthProxy's `PagesPath` points there. A page that is present replaces the built-in one |
| `dataProtection.claimName` | An existing PersistentVolumeClaim for AuthProxy's key ring, so a restart does not sign everyone out. It is `ReadWriteOnce`, so AuthProxy runs one replica and stops the old pod before it starts the new one |

With `onboarding`, AuthProxy also forwards the invitation paths on the public host, `/_invite` and `/.well-known/ante`, to Ante's Service: the operator declares a service for each. See [the onboarding values the operator derives](#onboarding-values-the-operator-derives).

The operator sets `Cratis__AuthProxy__RequireCanonicalAnonymousPaths` to `true` on every AuthProxy: a request to a path served without a session is refused with `404` unless its path is as it was sent, with no encoded character, no `.` or `..` segment and no empty segment. Such a path can be one path to AuthProxy and another to the service behind it.

## Signed forwarded identity

Set `authProxy.signForwardedIdentity: true` to have AuthProxy sign the identity it forwards, so the application accepts no identity that is not signed: identity headers that reach it any other way, from another workload in the cluster or over a route that does not pass AuthProxy, are not believed. The signed hop also comes with [rehearsals](#rehearsals), as a rehearsal reaches the application only in signed identity: a Performance that sets `rehearsals` (`selection: true`, a `selectionSource` or `switching: true`) is signed whether it asks or not. Either way AuthProxy must front an application the Performance runs. There is nothing to provide: the operator generates a 32-byte key for the Performance the first time the hop is signed, keeps it with the other generated keys and rotates it with them.

Without `signForwardedIdentity` and `rehearsals`, none of this is rendered. AuthProxy reaches the application over plain HTTP on `application.port`, a `tenancy.tenantsEndpoint` is called on the address it was given, and there is no `<name>-forwarded-identity` Secret, no port 8443 and no Kestrel or forwarded identity settings on the application. Removing both returns a Performance to this. The operator first puts AuthProxy and the application back on the plain hop with the rehearsal lock closed, then deletes `<name>-forwarded-identity` and forgets the key and certificates. When the Secret cannot be deleted, the condition `SignedHopRemoved` is `False` with the reason `SecretNotDeleted`, the phase stays `Progressing`, and the operator keeps the key and tries again on the next round; the lock stays closed.

| Side | What the operator sets |
| --- | --- |
| AuthProxy | `Cratis__AuthProxy__Services__application__ForwardedIdentity__Audience` and `__KeyId`, and `__SecretBase64` from the Secret `<name>-forwarded-identity` through a `secretKeyRef`. The proof is the HMAC proof (`v1`), and `v3` for a request in a rehearsal |
| The application | `Cratis__Arc__TrustForwardedIdentityHeaders` and `Cratis__Arc__ForwardedIdentity__Enabled` set to `true`, the same `__Audience`, and `__Keys__<n>__KeyId` and `__SecretBase64` for the current key and every replaced key it still accepts |

AuthProxy signs only over HTTPS, with a client certificate. The operator therefore also gives the Performance its own certificate authority, and from it a server certificate for `<name>-app` and a client certificate for AuthProxy. The application serves HTTPS on port 8443 for AuthProxy, through `Kestrel__Endpoints__Https__Url` and the certificate files under `/run/secrets/forwarded-identity`, and keeps serving HTTP on `application.port` (`Kestrel__Endpoints__Http__Url`) for its probes and for other workloads in the cluster. The certificates are renewed 30 days before they expire, which restarts the two workloads. AuthProxy trusts the Performance's authority, and the public roots of the operator's image for the hosts it calls on the public side, such as the invitation URLs.

The application must be an ASP.NET Core host that reads Kestrel's endpoints from configuration and uses Cratis Arc's forwarded identity verifier, and AuthProxy must be 2.76 or later; rehearsals need Arc 25.50 or later. When `tenancy.tenantsEndpoint` is on the application's Service, AuthProxy calls it on the HTTPS port and signs the call with the same key, as the application would not believe an unsigned one. A gateway and a published Stage application are not signed: the operator configures neither an upstream Service nor the Stage runtime.

## Sticky routing

Set `authProxy.stickyRouting: true` to have AuthProxy keep each browser on one replica of the application. Use it when a replica keeps state for a browser that its other replicas do not have, such as Arc live queries over server-sent events: the browser's stream and the requests that subscribe on it must reach the same replica, or the subscriptions are refused with `404`.

The operator adds a headless Service, `<name>-app-replicas`, with the application's selector, which resolves to each ready pod. AuthProxy finds the replicas through it and pins a browser to one with a signed affinity cookie. Requests to a replica keep the host of the application's Service, so a signed hop's certificate still matches. When a replica goes, its browsers move to another one. Turning the setting off removes the Service.

With a signed hop and a tenant list on the application it needs AuthProxy 4.0.1 or later, and it is refused together with `authProxy.upstream`. Several AuthProxy replicas share a pin only when they share the data protection key ring.

## Rehearsals

A rehearsal is a stage the application declares inside the production deployment, with its own data. `rehearsals` opens the two locks people need before they can select one and set availability overrides in it; both stay closed unless opened here. See AuthProxy's [rehearsals](https://github.com/Cratis/AuthProxy/blob/main/Documentation/configuration/rehearsals.md) and Arc's [selecting a rehearsal](https://github.com/Cratis/Arc/blob/main/Documentation/backend/csharp/rehearsals/selecting.md) for what each lock decides.

| Field | What it does |
| --- | --- |
| `selection` | The operator lock in AuthProxy, `Cratis__AuthProxy__Rehearsals__Selection__Enabled`. The application confirms each selection: `Selection__Service` is always the application. Default `false` |
| `selectionSource.url` | An operator console, such as Cratis Direct, that AuthProxy polls for the lock, so it opens and closes without a deployment. Its answer wins over `selection`, which applies until the source answers. An absolute https URL, `Cratis__AuthProxy__Rehearsals__Selection__Source__Url` |
| `selectionSource.credential` | The Secret (`name`, and `key`, by default `credential`) holding the credential AuthProxy identifies the environment with: 32 to 4096 visible ASCII characters. AuthProxy gets it through a `secretKeyRef` as `…Source__Credential`. When it is missing or not usable, the Performance is `Blocked` with the condition `RehearsalSelectionSource` |
| `switching` | Whether the application allows rehearsal switching, `Cratis__Arc__Switching__AllowRehearsalSwitching`, which the operator sets only when `true`. Its rehearsal declarations still decide who may select which rehearsal. Default `false` |

Setting any of the fields brings the [signed hop](#signed-forwarded-identity). A rehearsal reaches the application only over it, so `selection` and `selectionSource` need AuthProxy in front of an application the Performance runs; next to a gateway, a published Stage application or without AuthProxy they are a `SpecValid` problem, as is `switching` for a gateway or a published Stage application.

## Configure Ante

Beyond the [contract the operator derives](#onboarding-values-the-operator-derives), `onboarding` takes how Ante looks and a few rules:

| Field | What it does |
| --- | --- |
| `signUp`, `registrationEnabled`, `registrationReview` | `JoinTenant` closes self-service registration, so people get in by invitation only. `registrationReview` holds a completed sign-up for the application's review |
| `allowedLocales`, `defaultLocale` | The locales Ante offers |
| `audience`, `operatorAudience` | The names Ante is addressed by. Ante accepts only what a host addressed to `audience` (the name of the Performance followed by `.lobby` by default) and sends what nobody asked for, such as a self-service sign-up, to `operatorAudience` (the name of the Performance by default). The application tags the requests it appends with them: the operator sets `Ante__Audience` on the application to the same `audience`. Ante 2 and later refuse to start without both |
| `reservedOrganizationNames` | Organization names nobody can claim, compared ignoring case |
| `branding.logoUrl`, `customCssUrl` | A path on Ante's host, such as `/brand/logo.svg`, or an https URL |
| `branding.pageTitle`, `splashMessage` | The tab title, and the text announced while Ante loads |
| `branding.assets` | `configMapRef` and `files`: the keys of a ConfigMap Ante serves itself under `/brand/<key>`. Each key is its own mount, because a mounted folder exposes symbolic links that the file server reports with the wrong length |

The host store, the host application URL and the public address of the invitation links come from `application.eventStores[0]` and the first ingress host. Nothing to set.

## Run a Cratis Identity

`identity` runs the application's own access control: one [Cratis Identity](https://github.com/Cratis/Identity/blob/main/Documentation/deployment/cratis-identity-image-contract.md#access-control-without-the-issuer), run as access control only: the `cratis/identity` image with products and no issuer. It answers AuthProxy for the roles of the person who signed in, receives what the product's operator decides, and records it in the application's event store. Turn it on and name the product:

```yaml
identity:
  enabled: true
  product: 6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10
```

`product` is the id of the product as its operator knows it, such as the product's id in Cratis Direct. Everything else the operator derives:

| What | How |
| --- | --- |
| The key AuthProxy signs its calls with, and the certificate the service answers with | Generated, kept in `crm-signing-keys` and handed out through `crm-identity-keys`. They are the service's own: not the key or the authority of the [signed hop](#signed-forwarded-identity) to the application |
| AuthProxy's role authority | Added after the ones `authProxy.roleAuthorities` names, as `identity`, at `https://crm-identity:8443/.cratis/access/<product>/me`, signed. AuthProxy trusts the service's certificate authority beside the public roots |
| Where decisions are recorded | `application.eventStores[0]`, in the namespace of the tenant they are about |
| The service's own event store | `identity-crm`, or `identity.eventStore` |
| The naming of its events | The service names the properties of its own events in camelCase, as the products of Cratis do |
| The Ante lobby, with `onboarding` | The service asks the lobby as `crm.identity`, the lobby listens to it beside the application, and an invitation may grant the roles the application declares |

| Field | What it does |
| --- | --- |
| `image` | The per-application Cratis Identity image. Defaults to the version this operator was built for |
| `operatorStores` | The stores whose outbox publishes the operator's decisions. `Direct` when omitted |
| `declarationEnvironment` | The environment whose declaration of roles counts. `Production` when omitted |
| `ownerTenant` | The tenant of the organization that owns the solution, whose system owner roles go with its people into every tenant |
| `operators` | The subjects who may operate from the service's own shell. Nobody when empty |
| `initialAccess` | The places in tenants the product is given when it is deployed, each with `tenant`, `identityProvider`, `subject` and `role`. Identity records each once as if the operator had decided it, so the application needs no code of its own that deals with access |
| `resources` | The requests and limits of the container |

It needs `authProxy.enabled` and an entry in `application.eventStores`, and cannot be used with a gateway or a published Stage application. With `onboarding`, it also needs `onboarding.personas`, the personas an invitation may grant. The service is reachable inside the cluster only, and only AuthProxy calls it. Turning `identity` off again leaves the Deployment, the Service and the Secret in place until the Performance is deleted, as for Ante.

A new or changed Performance without the personas is refused, and what already runs is left alone. One that was accepted by an earlier operator and has not changed since keeps being reconciled: its `SpecValid` stays `True` with the reason `PersonasMissing`. Add the personas before you change anything else in it.

## An application with AuthProxy and Ante

This Performance runs the application, signs people in with GitHub, restricts the application to a GitHub team, lets people in by invitation only, brands Ante and publishes everything on one host. Every key below is a field of the spec.

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: Performance
metadata:
  name: keldakraft
  namespace: keldakraft
spec:
  productionRef:
    name: keldakraft
  application:
    image: ghcr.io/kelda/keldakraft:1.2.3
    eventStores: [KeldaKraft]
  environment:
    name: production
    configMapRef:
      name: keldakraft-environment   # holds ante.mongodb.server and the application's own keys
  authProxy:
    enabled: true
    providers:
      - kind: GitHub
        identity: GitHub
        credentialsSecretRef:
          name: keldakraft-github    # keys clientId and clientSecret
        scopes: [read:user, user:email, read:org]
    tenancy:
      # The application's Service is keldakraft-app. With rehearsals, AuthProxy calls it over the signed HTTPS hop.
      tenantsEndpoint: http://keldakraft-app:8080/api/internal/tenants/selectable
    requiredClaims:
      - claim: urn:github:organization
        anyOf: [kelda]
      - claim: urn:github:team
        anyOf: [kelda/staff]
    pages:
      configMapRef:
        name: keldakraft-authproxy-pages
    dataProtection:
      claimName: keldakraft-authproxy-keys
    resources:
      requests:
        cpu: 100m
        memory: 128Mi
  rehearsals:
    selection: true                  # the operator lock in AuthProxy
    selectionSource:
      url: https://direct.example.com/environments/production/rehearsal-selection
      credential:
        name: keldakraft-rehearsal-selection   # key credential
    switching: true                  # the application allows rehearsal switching
  onboarding:
    enabled: true
    signUp: JoinTenant
    personas: [Administrator, Member]
    allowedLocales: [en]
    reservedOrganizationNames: [admin, api, app]
    branding:
      logoUrl: /brand/logo.svg
      customCssUrl: /brand/lobby.css
      pageTitle: Kelda Kraft
      splashMessage: Loading Kelda Kraft
      assets:
        configMapRef:
          name: keldakraft-brand
        files: [logo.svg, lobby.css]
  ingress:
    enabled: true
    className: nginx
    hosts: [app.keldakraft.example.com]
    tlsIssuer:
      name: letsencrypt-prod
    annotations:
      # Observable queries are long-lived WebSockets that sit quiet for long stretches.
      nginx.ingress.kubernetes.io/proxy-read-timeout: "3600"
      nginx.ingress.kubernetes.io/proxy-send-timeout: "3600"
```

Register the callback `https://app.keldakraft.example.com/signin-github` with the GitHub OAuth app whose client id and secret are in `keldakraft-github`; a GitHub app has one callback, so each public host has its own. The organization must have approved the OAuth app, or its teams are never visible and `urn:github:team` never matches.

## Run only AuthProxy in front of a Service

Name an `authProxy.upstream` and the Performance is a gateway: it runs AuthProxy, the Ingress and nothing else. There is no application, no Ante and no Chronicle, so `application`, `onboarding`, `productionRef` and `chronicle` are refused next to it. This is how an operator console such as the Kubernetes dashboard, Grafana or the Chronicle Workbench gets the same sign-in and the same team restriction as the application.

```yaml
apiVersion: showrunner.cratis.io/v1alpha1
kind: Performance
metadata:
  name: keldakraft-operations
  namespace: keldakraft
spec:
  authProxy:
    enabled: true
    upstream:
      url: http://grafana.infrastructure.svc.cluster.local:3000/
      thirdParty: true               # the default: Grafana has no /.cratis/me to ask who is calling
    providers:
      - kind: GitHub
        identity: GitHub
        credentialsSecretRef:
          name: operations-github
        scopes: [read:user, user:email, read:org]
    tenancy:
      tenantId: Default
    requiredClaims:
      - claim: urn:github:organization
        anyOf: [kelda]
      - claim: urn:github:team
        anyOf: [kelda/staff]
  ingress:
    enabled: true
    className: nginx
    hosts: [operations.keldakraft.example.com]
    tlsIssuer:
      name: letsencrypt-prod
```

With `thirdParty: true` AuthProxy only decides who may get in and forwards to the upstream as a plain frontend. Set it to `false` for an upstream that is a Cratis service: AuthProxy then forwards to it as the backend too and asks it who is calling.

The Cratis environment is optional in a gateway. It is read only when `environment` is given or a provider has no `credentialsSecretRef`. Declare one gateway per console and host; the Performances share nothing but the namespace.

## Never half-configured

Nothing is created or changed until everything the Performance needs is in hand: a valid spec, the Chronicle connection, every sink the application uses, the resolved environment and every environment key the providers and onboarding need. When something is missing the phase is `Blocked`, the missing keys are listed in `status.missingEnvironmentKeys`, a condition says why, and the Deployments that already run are left as they are.

Use the condition to identify the missing input, supply the referenced resource or environment key, then inspect the status again.

## Status

| Field | Meaning |
| --- | --- |
| `phase` | `Pending`, `Blocked`, `Progressing`, `Ready` or `Expired` |
| `publicUrl` | `https://` and the first ingress host |
| `missingEnvironmentKeys` | The keys the environment lacks, while the phase is `Blocked` |
| `conditions` | `SpecValid`, `ChronicleConnection`, `SinksMapped`, `SinksReadable` and `SinksBound` (with `productionRef`), `GraphBound` (when the application reads the graph), `EnvironmentResolved`, `ProviderCredentialsResolved` (when a provider names `credentialsSecretRef`), `EnvironmentComplete`, `RehearsalSelectionSource` (with `rehearsals.selectionSource`), `SignedHopRemoved` (while `rehearsals` is being removed), and `ApplicationReady`, `AuthProxyReady`, `AnteReady`, `IdentityReady` per component |
| `signingKeys` | The key ids in use, including the forwarded identity key when the Performance sets rehearsals, the rotation counter applied and how many previous public keys are pinned |
| `runningVersion`, `versions`, `rollout` | The version of a [published Stage application](./published-stage-applications.md) that runs, its history and the rollout under way |
| `expiresAt`, `dataRetainedUntil` | When a [lifetime](./published-stage-applications.md#lifetime) ends, and until when the publisher should keep the data |
| `resourceUsage`, `currentPeriodUsage`, `lastPeriodUsage` | CPU and memory of the pods, accumulated from `metrics.k8s.io` |

After the workloads are applied, `Progressing` means one or more enabled component Deployments are not ready, or the Secret of a removed signed hop is not deleted yet; `Ready` means they are all ready. Use `ApplicationReady`, `AuthProxyReady`, `AnteReady` and `IdentityReady` to see which enabled component is still waiting. `publicUrl` reports the ingress address; it does not confirm DNS, TLS or sign-in.

Conditions and the status never contain a secret value.

## The pod of the application

These `application` settings shape the pod of an application you built. They do not apply to a published application, whose pod Stage Manager shapes itself; naming one there is a `SpecValid` problem.

| Field | Meaning |
| --- | --- |
| `strategy` | `RollingUpdate` starts the new pod before it stops the old one. `Recreate` stops the old pod first, so two never share state: use it for an application that hosts a single-replica silo. Empty keeps the cluster's default |
| `imagePullSecrets` | The names of the Secrets the image is pulled with, for the application and its init containers |
| `probes` | `readinessPath`, `livenessPath` and `startupPath`, HTTP paths starting with `/`. Without `readinessPath` readiness checks the port; without the others there is no such check. Liveness and readiness wait for startup, for up to five minutes |
| `resources` | `requests` and `limits` by resource name, such as `cpu: 250m` and `memory: 512Mi`. None are set when it is left out |
| `nodeSelector` | The node labels the pods must match |
| `volumes`, `volumeMounts` | A volume is an `EmptyDir`, or an existing `PersistentVolumeClaim` named by `claimName`; Stage Manager never creates or deletes the claim, so its data outlives the Performance. A mount names the `volume`, the absolute `path` and whether it is `readOnly` |
| `initContainers` | Containers that run to completion, in order, before the application starts. Each has a `name`, an `image` (the application's by default), `command`, `args`, plain `environment` and `volumeMounts`. They get no Secret from the Performance: put no secret in `environment` |
| `settings` | Plain settings, each an environment variable of that name: `Diorama__Orleans__Clustering: MongoDB` is the setting `Diorama:Orleans:Clustering` to .NET |
| `secrets` | Confidential settings, each an environment variable that Kubernetes fills from `secretRef` (a Secret in the namespace of the Performance, and a key). The value is never in the spec, and a changed Secret rolls the pods. A missing Secret or key is the condition `ApplicationSecretsResolved` |
| `trustedAuthorities` | Public certificates, each a PEM certificate in a key of a Secret, that the application trusts beside the public authorities, such as the authority behind the certificate of a Chronicle server. They are mounted in `/run/secrets/trusted-authorities` and `SSL_CERT_DIR` names that folder after `/etc/ssl/certs` |
| `egress` | The destinations the pods may connect to, as rules of `ports` and a `cidr`, a `namespace`, or neither for every public address except the private ranges. Naming any rule isolates the pods for egress: they then reach DNS, their own namespace and these destinations only. It is a NetworkPolicy named `<name>-egress`, deleted when the rules are removed. Egress rules apply to a published application too |

```yaml
application:
  image: registry.example.com/crm:1.0
  strategy: Recreate
  imagePullSecrets: [registry]
  probes:
    startupPath: /health/startup
    livenessPath: /health/live
    readinessPath: /health/ready
  volumes:
    - name: chronicle-trust
  volumeMounts:
    - volume: chronicle-trust
      path: /trust
      readOnly: true
  initContainers:
    - name: import-trust
      command: ["/bin/sh", "-c", "cp /etc/ssl/certs/* /trust"]
      volumeMounts:
        - volume: chronicle-trust
          path: /trust
  egress:
    - ports: [587]
  settings:
    Crm__Orleans__Clustering: MongoDB
  secrets:
    - name: Cratis__MongoDB__Server
      secretRef: { name: crm-mongodb, key: uri }
  trustedAuthorities:
    - { name: chronicle-authority, key: ca.crt }
```

The `environment` is optional. An application that is given everything in `settings` and `secrets`, and whose providers name a `credentialsSecretRef`, needs none; the Performance then names no environment and none is read. Name one only for what still lives in a Cratis environment file, such as the values of an Entra ID or OpenID provider, or Ante's MongoDB server.

An application that runs more than one component, such as an ingest or processing worker next to the application, is one Performance per component, all with the same `productionRef`. Each is its own workload with its own image, environment and lifetime. A Performance without `authProxy` or `onboarding` runs the application alone.

`imageRetention` says how many versions of this Performance's container images the [image retention](./image-retention.md) keeps on every node: a whole number of 1 or more, and the cluster's `imageRetention.keep` (2 by default) when omitted. It has an effect only where the chart enables image retention.

## Application, lifetime and usage

`application.published` runs the application as a published Stage application instead of an image you built; see [Run a published Stage application](./published-stage-applications.md). It is an alternative application path, not a further step in deploying an ordinary image.

`lifetime` (`permanent: true`, or `until`) applies to every Performance: at `until` the workloads are scaled to zero, the Ingress is removed and the phase is `Expired`. The shared [lifetime reference](./published-stage-applications.md#lifetime) covers retention and resuming a Performance as well as expiry. Usage is sampled from the metrics API on every reconciliation, which is every 30 seconds for a published application.

## Signing keys

The operator generates the key Ante signs invitations with, the key AuthProxy signs attestations with, with rehearsals the [forwarded identity key and certificates](#signed-forwarded-identity), and with `identity.enabled` the key and the certificate of the [Cratis Identity](#run-a-cratis-identity), and keeps them in `crm-signing-keys`. Raise `spec.signingKeys.rotation` to rotate them all. The public half of each replaced key stays pinned (`signingKeys.retainPrevious`, two by default): Ante verifies invitations signed with a previous key, and Ante's attestation trust lists every pinned AuthProxy key. The application keeps accepting as many replaced forwarded identity keys, at most seven, and AuthProxy keeps trusting as many replaced certificate authorities.

With the signed hop, rotation restarts AuthProxy and the application together. Until both have rolled, a request signed with the new key can reach an application pod that only knows the old one, and is refused as unsigned: rotate when a short interruption is acceptable.

## Onboarding values the operator derives

The Performance spec carries the providers and the onboarding behavior; the values come from the environment. The operator derives the rest of both contracts so nobody writes them twice: the invitation issuer and audience (`urn:cratis:ante:<store>:<namespace>`), the AuthProxy attestation issuer and audience, the public URLs and the generated keys. With `onboarding.attestedProviders` set, Ante runs attested invitation exchange against AuthProxy's attestations; without it, the operator asks Ante for the legacy exchange (`Ante__Invitations__Exchange__Mode=Legacy`), because Ante 3 defaults to attested and refuses to start without the attestation trust. With attested exchange the invitation link is what admits a person: whoever holds it accepts it once, with whichever account they sign in with, and the email of that account is not compared with the invited address. To bind an invitation to the invited address instead, set `onboarding.requireRecipientEmail: true`. The operator then sets `Cratis__AuthProxy__Invite__RequireVerifiedEmail=true`, so AuthProxy accepts only a sign-in whose verified email equals the invited address and sends that email to Ante, and `Ante__Invitations__Exchange__RequireRecipientEmailEvidence=true`, so Ante refuses a completion without it; the two are always on together. Without it, the operator sets the Ante setting to `false`. Attested providers must then report a verified email: an OpenID Connect provider through `email_verified`, GitHub through the account's verified primary address. An invitee whose provider reports no verified email, or a different one, is refused. A provider that signs people in from any directory, such as Microsoft through the `common` authority, is attested with the issuer `https://login.microsoftonline.com/{tenantid}/v2.0` (Ante 3.1 or later).

AuthProxy forwards every request it lets through to the application's Service, `<name>-app`: the operator sets `Cratis__AuthProxy__Services__application__Backend__BaseUrl` and `…Frontend__BaseUrl` to it, over HTTP on `application.port` (9090 for a published application), or over HTTPS on port 8443 when the Performance sets rehearsals (see [Signed forwarded identity](#signed-forwarded-identity)).

AuthProxy's onboarding URLs are on the public host, as its contract requires HTTPS outside development. AuthProxy calls them there, and nothing but AuthProxy answers on the public host, so the operator has AuthProxy forward them to Ante's in-cluster Service: it declares two services of its own, `lobbyinvite` for `/_invite` and `lobbykeys` for `/.well-known/ante`, both served without a session and without a tenant. Ante checks the proof each invitation call carries in its `Authorization` header, so that header is passed on under `/_invite` only, and no identity or tenant header a caller sent reaches Ante on either path. Do not route these paths to Ante with an Ingress of your own: a request that does not pass AuthProxy keeps the identity headers its caller wrote. The operator also sets `Cratis__AuthProxy__Invite__Lobby__Backend__BaseUrl` to Ante's Service: the contract key `onboarding.lobbyBackendBaseUrl` only accepts HTTPS, so it is not used. Set that key in the environment only to name another address; it wins.

Ante's pages, where an invited person sets their name and joins, are served under `/lobby` on the public host, and AuthProxy sends an invitee there once the invitation is exchanged (`onboarding.lobbyFrontendBaseUrl` is `https://<host>/lobby/`). The operator declares a second AuthProxy service, `lobby`, with the path prefix `/lobby`, both endpoints on Ante's Service and `Tenantless=true`, so a person who signed in but belongs to no organization yet reaches it instead of the no-organization page; the application service gets `Default=true` and keeps every other path. Ante gets `Ante__PathBase=/lobby` and trusts the identity AuthProxy forwards (`Cratis__Arc__TrustForwardedIdentityHeaders=true`); it removes forwarded identity from requests that do not arrive under the path, such as the invitation paths the ingress routes to it directly. Branding paths (`branding.logoUrl`, `branding.customCssUrl`) are paths within the lobby: `/brand/logo.svg` is loaded from `/lobby/brand/logo.svg`. This needs Ante 3.2 or later and AuthProxy 3.3 or later.
