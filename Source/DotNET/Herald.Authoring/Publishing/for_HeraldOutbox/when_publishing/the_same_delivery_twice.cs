// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.given;

namespace Cratis.Showrunner.Herald.Authoring.Publishing.for_HeraldOutbox.when_publishing;

/// <summary>
/// A redelivery appends nothing a second time.
/// </summary>
public class the_same_delivery_twice : a_herald_outbox
{
    async Task Because()
    {
        await Recorded(
            new EmailLookDecided("production", "#112233", "Footer", "r2"),
            new EmailRequestDecided("r4", "production", "invitation", "ada@example.com", "Ada", "nb-NO", new Dictionary<string, string>()));
        await DeliverEverything();
        await DeliverEverything();
        await ReadPublished();
    }

    [Fact] void should_publish_each_decision_once() => _published.Count.ShouldEqual(2);
}
#endif
