// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.Herald.Contracts.Emails;
using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Contracts.for_ContractEventTypes;

/// <summary>
/// Herald's facts are recorded in the event log of the application that sends the email, against whatever the email
/// was about, so a host can project them. They are therefore private to that store: public events are only accepted
/// by the outbox. The events between a product and its operator are the opposite: each one is public and addressed to an
/// audience, so only what the operator and the product both subscribe to crosses. No contract may claim an origin store,
/// because every application is its own store.
/// </summary>
public class when_inspecting_their_origin : Specification
{
    Type[] _eventTypes = [];
    Type[] _facts = [];
    Type[] _operatorEvents = [];

    void Because()
    {
        _eventTypes =
        [
            .. typeof(EmailSent).Assembly.GetTypes().Where(type => Attribute.IsDefined(type, typeof(EventTypeAttribute))),
        ];
        _facts = [.. _eventTypes.Where(type => type.Namespace == typeof(EmailSent).Namespace)];
        _operatorEvents = [.. _eventTypes.Where(type => type.Namespace == typeof(EmailKindsDeclared).Namespace)];
    }

    [Fact] void should_find_every_contract() => Assert.Equal(13, _eventTypes.Length);
    [Fact] void should_find_the_three_facts_of_an_email() => Assert.Equal(3, _facts.Length);
    [Fact] void should_not_declare_an_origin_store_on_the_assembly() => Assert.False(Attribute.IsDefined(typeof(EmailSent).Assembly, typeof(EventStoreAttribute)));
    [Fact] void should_not_declare_an_origin_store_on_any_contract() => Assert.DoesNotContain(_eventTypes, type => type.GetEventStoreName() is not null);
    [Fact] void should_keep_every_fact_private_to_the_event_log() => Assert.DoesNotContain(_facts, type => Attribute.IsDefined(type, typeof(PublicAttribute), false));
    [Fact] void should_make_every_operator_event_public() => Assert.All(_operatorEvents, type => Assert.True(Attribute.IsDefined(type, typeof(PublicAttribute), false), type.Name));
    [Fact] void should_address_every_operator_event_to_an_audience() => Assert.All(_operatorEvents, type => Assert.True(Attribute.IsDefined(type, typeof(AudienceAttribute), false), type.Name));
}
#endif
