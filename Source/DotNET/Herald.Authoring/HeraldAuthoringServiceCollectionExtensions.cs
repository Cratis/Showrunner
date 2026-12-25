// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Authoring;
using Cratis.Showrunner.Herald.Authoring.Receiving;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding Herald's authoring services to a service collection.
/// </summary>
public static class HeraldAuthoringServiceCollectionExtensions
{
    /// <summary>
    /// Adds the services Herald's authoring commands and queries use. Authorization is the host's: register the policies
    /// named <see cref="HeraldAuthoring.ManagePolicy"/> and <see cref="HeraldAuthoring.ReadPolicy"/>. A host that registers none
    /// admits nobody.
    /// </summary>
    /// <remarks>
    /// To hear back from products, name their event stores in <see cref="HeraldAuthoringOptions.ProductStores"/> together with
    /// the <see cref="HeraldAuthoringOptions.Audience"/> they report to; without them the operator can decide and request, and
    /// reads nothing back.
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configure">Configures the authoring side; optional.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddHeraldAuthoring(this IServiceCollection services, Action<HeraldAuthoringOptions>? configure = null)
    {
        var options = services
            .AddOptions<HeraldAuthoringOptions>()
            .Validate(settings => settings.ProductStores.Count == 0 || !string.IsNullOrWhiteSpace(settings.Audience), "Herald authoring needs the audience the products report to when it connects to them: set HeraldAuthoringOptions.Audience in AddHeraldAuthoring.")
            .Validate(settings => settings.PollingInterval > TimeSpan.Zero, "Herald authoring polls at an interval: set HeraldAuthoringOptions.PollingInterval to more than zero.")
            .ValidateOnStart();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ProductEventTranslator>();
        services.TryAddSingleton<ProductSubscriptions>();
        services.AddHostedService<HeraldAuthoringWorker>();
        return services;
    }
}
