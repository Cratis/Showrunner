// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Reflection;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Contracts.for_ContractEventTypes;

/// <summary>
/// The audience events have one generation, the latest. Naming a system or a rehearsal is part of that one shape, added in
/// place, so there is nothing to migrate between and nothing a reader has to upcast. Every fact a product reports about what
/// it declares is a first generation that starts with the product and the environment, and holds nothing that may be missing.
/// </summary>
public class when_declaring_the_audience_events : Specification
{
    static readonly Type[] _productFacts =
    [
        .. typeof(AudienceGranted).Assembly.GetTypes().Where(type =>
            type.Namespace == typeof(AudienceDecisionReceived).Namespace &&
            type != typeof(AudienceDecisionReceived) &&
            Attribute.IsDefined(type, typeof(EventTypeAttribute)))
    ];

    [Fact] void should_have_one_generation_of_the_grant() => Assert.Equal(1u, typeof(AudienceGranted).GetEventType().Generation.Value);
    [Fact] void should_have_one_generation_of_the_withdrawal() => Assert.Equal(1u, typeof(AudienceWithdrawn).GetEventType().Generation.Value);
    [Fact] void should_have_one_generation_of_the_receipt() => Assert.Equal(1u, typeof(AudienceDecisionReceived).GetEventType().Generation.Value);
    [Fact] void should_have_one_generation_of_the_suspension() => Assert.Equal(1u, typeof(PartSuspended).GetEventType().Generation.Value);
    [Fact] void should_have_one_generation_of_the_resumption() => Assert.Equal(1u, typeof(PartResumed).GetEventType().Generation.Value);
    [Fact] void should_report_every_product_fact_as_an_event_of_the_first_generation() => Assert.DoesNotContain(_productFacts, type => type.GetEventType().Generation.Value != 1u);
    [Fact] void should_start_every_product_fact_with_the_product_and_the_environment() => Assert.DoesNotContain(_productFacts, type => !type.GetConstructors().Single().GetParameters().Take(2).Select(parameter => parameter.ParameterType).SequenceEqual([typeof(Product), typeof(EnvironmentName)]));
    [Fact] void should_have_no_nullable_property_on_any_product_fact() => Assert.DoesNotContain(_productFacts.SelectMany(type => type.GetProperties()), property => new NullabilityInfoContext().Create(property).ReadState == NullabilityState.Nullable);
    [Fact] void should_not_declare_any_migration() => Assert.DoesNotContain(typeof(AudienceGranted).Assembly.GetTypes(), type => type.Name.EndsWith("Migration", StringComparison.Ordinal));
    [Fact] void should_keep_the_audience_levels_that_shipped_where_they_were() => Assert.Equal([0, 1, 2, 3], new[] { (int)AudienceLevel.Tenant, (int)AudienceLevel.User, (int)AudienceLevel.System, (int)AudienceLevel.NamedSystem });
    [Fact] void should_add_the_rehearsal_audience_level_after_them() => Assert.Equal(4, (int)AudienceLevel.Rehearsal);
    [Fact] void should_keep_the_suspension_levels_that_shipped_where_they_were() => Assert.Equal([0, 1, 2], new[] { (int)SuspensionLevel.Tenant, (int)SuspensionLevel.User, (int)SuspensionLevel.System });
    [Fact] void should_add_the_rehearsal_suspension_level_after_them() => Assert.Equal(3, (int)SuspensionLevel.Rehearsal);
}
#endif
