---
title: GuestList
description: Audience grants for a product - which audiences a tenant, a user or the system is in - published by an operator and received once by the product.
---

GuestList carries one decision from the people running a product to the product itself: this tenant, this user or the system is in this audience. The audience is a name the model declares, such as `Plus`. What the product does with it, for example gating a feature on it, is the product's own business; GuestList only records who is on which list.

Nothing in GuestList depends on Direct. The operator side is a package any Arc application with a Chronicle event store can host, and the product side is a package that only receives. Box Office module entitlements are separate and unchanged: Box Office still decides what a tenant has bought, and GuestList decides which audiences someone is in.

- [How GuestList works](./how-guestlist-works.md): the levels, how the newest decision wins and what stays when the link is down.
- [Receive audiences in a product](./receive-audiences-in-a-product.md): add the product side and read what it recorded.
- [Feed the availability engine](./feed-the-availability-engine.md): hand the product's audiences to the Arc availability engine, reactive to change.
- [Report the roles a product declares](./report-the-roles-a-product-declares.md): tell the operator, one fact per change, which roles the product declares and what its commands and queries require.
- [Report what the model declares](./report-what-the-model-declares.md): tell the operator, one fact per change, which parts, audiences, gates, rehearsals and systems the product declares, and which decisions arrived.
- [Grant audiences as an operator](./grant-audiences-as-an-operator.md): host the commands and the outbox, with or without Direct.
- [Contracts](./contracts.md): the public events, their fields and the schema snapshot.

| Package | What it is |
| --- | --- |
| `Cratis.Showrunner.GuestList.Contracts` | The public events and the types they carry |
| `Cratis.Showrunner.GuestList` | The product side: inbox, read models and queries |
| `Cratis.Showrunner.GuestList.Availability` | Optional: feeds the Arc availability engine from the product's local audiences, and reports what the product declares. See [Feed the availability engine](feed-the-availability-engine.md) |
| `Cratis.Showrunner.GuestList.Authoring` | The operator side: commands, queries and the outbox |
