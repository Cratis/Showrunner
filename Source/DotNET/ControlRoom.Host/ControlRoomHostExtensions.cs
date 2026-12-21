// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProtoBuf.Grpc.Server;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Adds the control plane's end of the tunnel to an ASP.NET Core application.
/// </summary>
public static class ControlRoomHostExtensions
{
    /// <summary>
    /// Registers the tunnel endpoint and its sessions. The caller registers an <see cref="IControlRoomAuthority"/>, and configures Kestrel to ask for a
    /// client certificate on the tunnel's host (<c>ClientCertificateMode.AllowCertificate</c>); the endpoint itself checks the certificate against the authority.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <returns>The <see cref="IServiceCollection"/>, for chaining.</returns>
    public static IServiceCollection AddControlRoomHost(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddCodeFirstGrpc();
        services.TryAddSingleton<ControlRoomSessions>();
        services.TryAddSingleton<IControlRoomSessions>(_ => _.GetRequiredService<ControlRoomSessions>());
        return services;
    }

    /// <summary>
    /// Maps the tunnel endpoint.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The <see cref="GrpcServiceEndpointConventionBuilder"/> of the endpoint, for requiring a host or a policy.</returns>
    public static GrpcServiceEndpointConventionBuilder MapControlRoomTunnel(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGrpcService<ControlRoomTunnelService>();
}
