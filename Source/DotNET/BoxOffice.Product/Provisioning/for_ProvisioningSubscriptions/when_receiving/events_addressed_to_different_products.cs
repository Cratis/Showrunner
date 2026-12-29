// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.Showrunner.BoxOffice.Product.Provisioning.for_TenantRegistrations.given;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning.for_ProvisioningSubscriptions.when_receiving;

public class events_addressed_to_different_products : a_tenant_registration
{
    readonly List<string> _provisioned = [];
    readonly List<string> _closed = [];
    Func<TenantRegistered, EventContext, Task> _onRegistered;
    Func<TenantClosing, EventContext, Task> _onClosing;

    async Task Establish()
    {
        _provisioner
            .Provision(Arg.Do<TenantToProvision>(tenant => _provisioned.Add(tenant.Tenant.Value)), Arg.Any<CancellationToken>())
            .Returns(TenantProvisioning.Refused("Not in this specification"));
        _closing
            .Closing(Arg.Do<TenantId>(tenant => _closed.Add(tenant.Value)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var reactor = Substitute.For<IReactorBuilder>();
        reactor.OnEventSequence(Arg.Any<EventSequenceId>()).Returns(reactor);
        reactor.NotReplayable().Returns(reactor);
        reactor.On(Arg.Do<Func<TenantRegistered, EventContext, Task>>(handler => _onRegistered = handler)).Returns(reactor);
        reactor.On(Arg.Do<Func<TenantClosing, EventContext, Task>>(handler => _onClosing = handler)).Returns(reactor);

        var reactors = Substitute.For<IReactors>();
        await reactors.Register(Arg.Any<ReactorId>(), Arg.Do<Action<IReactorBuilder>>(define => define(reactor)));
        var store = Substitute.For<IEventStore>();
        store.Reactors.Returns(reactors);

        await new ProvisioningSubscriptions(
            new ServiceCollection().AddSingleton(_registrations).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new BoxOfficeOptions { ProductAudience = "ledger", OperatorAudience = "operator", OperatorStores = ["Direct"] })).Register(store);
    }

    async Task Because()
    {
        await Receive("own", "ledger");
        await Receive("other", "studio");
        await Receive("unaddressed");
    }

    [Fact] void should_provision_only_tenants_not_addressed_to_another_product() => _provisioned.ShouldContainOnly("own", "unaddressed");
    [Fact] void should_close_only_tenants_not_addressed_to_another_product() => _closed.ShouldContainOnly("own", "unaddressed");

    async Task Receive(string tenant, params string[] audiences)
    {
        var context = _context with { NamedTags = [.. audiences.Select(audience => new NamedTag(WellKnownTags.Audience, audience))] };
        await _onRegistered(Registered with { TenantId = new TenantId(tenant) }, context);
        await _onClosing(new TenantClosing(new TenantId(tenant)), context);
    }
}
#endif
