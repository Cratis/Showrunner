// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Showrunner.Watchdog.Contracts.Systems;

namespace Cratis.Showrunner.Watchdog.Contracts.for_ContractEventTypes;

/// <summary>
/// The watchdog publishes what changed through the outbox of an event store: findings and its own state. Every contract is a public event
/// and none claims an origin store.
/// </summary>
public class when_inspecting_the_contracts : Specification
{
    Type[] _eventTypes = [];

    void Because() => _eventTypes =
    [
        .. typeof(WatchdogFindingRaised).Assembly.GetTypes().Where(type => Attribute.IsDefined(type, typeof(EventTypeAttribute))),
    ];

    [Fact] void should_find_the_facts() => Assert.Equal(["IdentityDetected", "IdentityNoLongerDetected", "LobbyDetected", "LobbyNoLongerDetected", "WatchdogFindingRaised", "WatchdogFindingRecovered", "WatchdogStatusChanged"], _eventTypes.Select(type => type.Name).Order(StringComparer.Ordinal));
    [Fact] void should_publish_every_contract() => Assert.All(_eventTypes, type => Assert.True(Attribute.IsDefined(type, typeof(PublicAttribute), false), type.Name));
    [Fact] void should_not_declare_an_origin_store_on_the_assembly() => Assert.False(Attribute.IsDefined(typeof(WatchdogFindingRaised).Assembly, typeof(EventStoreAttribute)));
    [Fact] void should_not_declare_an_origin_store_on_any_contract() => Assert.DoesNotContain(_eventTypes, type => type.GetEventStoreName() is not null);
}
#endif
