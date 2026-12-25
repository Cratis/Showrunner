// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Ante;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for sending Ante's invitation emails with Herald.
/// </summary>
public static class HeraldAnteServiceCollectionExtensions
{
    /// <summary>
    /// Sends the invitation email for every token Ante issues. Herald must be added too, with
    /// <c>AddHerald</c>, and the application's event store must receive Ante's outbox.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <param name="configure">Configures the <see cref="HeraldAnteOptions"/>.</param>
    /// <returns>The <see cref="IServiceCollection"/> for continuation.</returns>
    public static IServiceCollection AddHeraldAnte(this IServiceCollection services, Action<HeraldAnteOptions> configure)
    {
        services.Configure(configure);
        services.AddOptions<HeraldAnteOptions>().Validate(
            options => Uri.TryCreate(options.PublicBaseAddress, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp),
            "Set HeraldAnteOptions.PublicBaseAddress to the public address of the proxy that handles /invite/{token}.");
        services.TryAddSingleton<IInvitationRejections, LoggingInvitationRejections>();
        return services;
    }
}
