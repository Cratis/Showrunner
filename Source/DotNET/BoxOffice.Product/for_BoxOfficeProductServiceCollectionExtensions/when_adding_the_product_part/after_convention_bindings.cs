// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Transactions;
using Cratis.DependencyInjection;
using Cratis.Showrunner.BoxOffice.Product.Activity;
using Cratis.Showrunner.BoxOffice.Product.Direct;
using Cratis.Showrunner.BoxOffice.Product.Provisioning;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.BoxOffice.Product.for_BoxOfficeProductServiceCollectionExtensions.when_adding_the_product_part;

/// <summary>
/// An application that binds every class by convention before it adds the product part, which is how a Cratis Arc application starts.
/// What the product part keeps state in must still be one instance for the whole process: a form token signed with a different key on
/// every request never validates, and an attempt limiter that starts empty on every request never limits.
/// </summary>
public class after_convention_bindings : Specification
{
    ServiceCollection _services;
    ServiceProvider _provider;

    void Because()
    {
        var applicationStore = Substitute.For<IEventStore>();
        applicationStore.Name.Returns(new EventStoreName("Ledger"));
        _services = new ServiceCollection();
        _services.AddLogging();
        _services.AddSingleton(Substitute.For<IChronicleClient>());
        _services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ChronicleClientOptions()));
        _services.AddSingleton(Substitute.For<IReadModels>());
        _services.AddSingleton(Substitute.For<IUnitOfWorkManager>());
        _services.AddScoped(_ => applicationStore);
        _services.AddSingleton(Substitute.For<IProvisionTenants>());
        _services.AddSelfBindings();
        _services.AddBoxOfficeProduct(product => product.ConfigureBoxOffice(box => { box.OperatorStores = ["Direct"]; box.ProductAudience = "product"; box.OperatorAudience = "operator"; }));
        _provider = _services.BuildServiceProvider();
    }

    [Fact] void should_sign_the_form_with_one_key_for_the_whole_process() => _provider.GetRequiredService<DirectForgery>().TokenFor("1").ShouldEqual(_provider.GetRequiredService<DirectForgery>().TokenFor("1"));

    [Fact] void should_validate_a_token_it_issued_on_an_earlier_request() => _provider.GetRequiredService<DirectForgery>().IsValid(_provider.GetRequiredService<DirectForgery>().TokenFor("1"), "1").ShouldBeTrue();

    [Fact] void should_count_the_attempts_in_one_limiter() => ReferenceEquals(_provider.GetRequiredService<AttemptLimiter>(), _provider.GetRequiredService<AttemptLimiter>()).ShouldBeTrue();

    [Fact] void should_keep_the_connection_as_a_singleton() => LifetimeOf<DirectConnection>().ShouldEqual(ServiceLifetime.Singleton);

    [Fact] void should_keep_the_activity_reporter_as_a_singleton() => LifetimeOf<ActivityReporter>().ShouldEqual(ServiceLifetime.Singleton);

    ServiceLifetime LifetimeOf<T>() => _services.Last(descriptor => descriptor.ServiceType == typeof(T)).Lifetime;
}
#endif
