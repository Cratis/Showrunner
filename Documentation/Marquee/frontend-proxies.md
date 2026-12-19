---
title: Frontend proxies
description: The @cratis/showrunner.marquee and @cratis/showrunner.marquee.authoring packages - the generated TypeScript proxies for Marquee's commands and queries.
---

Arc generates a TypeScript proxy for every command and query. Marquee ships them in two packages that do not depend on React themselves, because the people who write announcements and the people who read them use different applications.

| Package | Proxies | Backend |
| --- | --- | --- |
| `@cratis/showrunner.marquee` | `AnnouncementsForMe`, `AnnouncementForMe`, `AcknowledgeAnnouncement`, `Display` and `Importance` | `Cratis.Showrunner.Marquee` |
| `@cratis/showrunner.marquee.authoring` | `AuthorAnnouncement`, `AmendAnnouncement`, `RetargetAnnouncement`, `WithdrawAnnouncement`, `ForProduct`, `Announcement`, `Audience`, `AudienceKind`, `Display` and `Importance` | `Cratis.Showrunner.Marquee.Authoring` |

```shell
yarn add @cratis/showrunner.marquee @cratis/arc @cratis/arc.react @cratis/fundamentals
```

`@cratis/arc`, `@cratis/arc.react` and `@cratis/fundamentals` are peer dependencies, so the application decides their versions. Use the package version that matches the NuGet packages: everything in Showrunner is released together with one version.

```ts
import { AnnouncementsForMe, AcknowledgeAnnouncement } from '@cratis/showrunner.marquee';

const [announcements] = AnnouncementsForMe.use();
const acknowledge = new AcknowledgeAnnouncement();
acknowledge.announcementId = announcements.data[0].id;
await acknowledge.execute();
```

`AnnouncementsForMe.use()` is a React hook and an observable query: `announcements.data` updates as the backend publishes changes. The example takes the first announcement without checking that there is one; a real component checks `announcements.data.length` first.

The proxies are generated from the C# code on a Debug build; never edit them. CI rebuilds in Debug and fails when the committed proxies differ.

The components that use the receiving proxies are in `@cratis/showrunner.marquee.react`; see [Add announcements to a product](./add-announcements-to-a-product.md).

## What each proxy is

Every proxy is a class generated from a backend type. A command proxy such as `AcknowledgeAnnouncement` has a property for each command parameter, an `execute()` method, and a static `use()` hook that returns the command for a React component. A query proxy such as `AnnouncementsForMe` has the same static `use()` hook, plus `useWithPaging`, `useSuspense` and `useChangeStream`. A query that takes parameters, such as `ForProduct`, accepts them as the first argument: `ForProduct.use({ product: 'ledger' })`. The route each proxy calls is part of the generated code:

| Proxy | Route |
| --- | --- |
| `AnnouncementsForMe` | `/api/viewing/announcements-for-me` |
| `AcknowledgeAnnouncement` | `/api/acknowledging/acknowledge-announcement` |
| `AuthorAnnouncement` | `/api/author-announcement` |
| `AmendAnnouncement` | `/api/amend-announcement` |
| `RetargetAnnouncement` | `/api/retarget-announcement` |
| `WithdrawAnnouncement` | `/api/withdraw-announcement` |
| `ForProduct` | `/api/announcements/for-product` |

## Use the authoring proxies

The authoring package is for the application where operators write announcements. Install it with the same peer dependencies:

```shell
yarn add @cratis/showrunner.marquee.authoring @cratis/arc @cratis/arc.react @cratis/fundamentals
```

An announcement needs an id you choose, a product, an audience, a title, how it is shown and how important it is. The window and the body are optional.

```ts
import { Guid } from '@cratis/fundamentals';
import { AuthorAnnouncement, Audience, AudienceKind, Display, Importance } from '@cratis/showrunner.marquee.authoring';

const audience = new Audience();
audience.kind = AudienceKind.everyone;
audience.tenantIds = [];
audience.module = '';
audience.plan = '';

const author = new AuthorAnnouncement();
author.announcementId = Guid.create();
author.product = 'ledger';
author.audience = audience;
author.title = 'Planned maintenance';
author.display = Display.banner;
author.importance = Importance.warning;

const result = await author.execute();
```

`result.isSuccess` tells you whether the backend accepted the command. The generated `AuthorAnnouncementValidator` also checks on the client that the audience, product and title are set and that the title is at most 100 characters. To list what a product has authored, withdrawn announcements included, use `ForProduct.use({ product: 'ledger' })` in a component. [Authoring](./authoring.md) describes the commands and what the backend refuses.

## Why there are two packages

The packages follow the two backends. Products that show announcements reference `Cratis.Showrunner.Marquee`. The application where operators write them references `Cratis.Showrunner.Marquee.Authoring`, and a product has no use for the authoring commands. Splitting the packages keeps the authoring proxies out of every product's frontend.

There is a second reason in the backend project. The authoring project's `.csproj` notes that its proxies go to a separate npm package because two generators cannot share an output folder. Each backend project writes to its own folder under `Source/JavaScript`.

Both packages therefore contain their own `Display` and `Importance` enums, with the same members and values. TypeScript treats the two copies as different types, so an enum value from one package does not type-check where the other package's type is expected. Import the enum from the package whose proxy you are calling.

## How the proxies are kept current

The generator is the `Cratis.Arc.ProxyGenerator.Build` package, referenced by each backend project. It runs when you build the solution in Debug and writes into `Source/JavaScript/Marquee` and `Source/JavaScript/Marquee.Authoring`; Release builds skip it. Every generated file starts with a `DO NOT EDIT` header. The `build.yml` workflow builds `Showrunner.slnx` in Debug and fails if `git status` shows a change under a package folder, so a backend change must be committed together with the regenerated proxies. The publish workflow does not regenerate them.

## What can go wrong

- **Missing peer dependency.** The proxies import from `@cratis/arc`, `@cratis/arc.react` and `@cratis/fundamentals`. Install all three, within the version ranges in the package's `peerDependencies`.
- **Authoring calls are refused.** Every authoring command and query requires an authorization policy that your host must register; see [Authoring](./authoring.md#add-authoring-to-an-application).
- **Package and backend versions differ.** Use the same version for the npm packages and the NuGet packages.
