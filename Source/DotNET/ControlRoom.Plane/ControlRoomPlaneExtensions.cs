// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Authentication;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Authority;
using Cratis.Showrunner.ControlRoom.Plane.Enrolling;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Granting;
using k8s;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane;

/// <summary>
/// Adds the control room control plane to an application.
/// </summary>
public static class ControlRoomPlaneExtensions
{
    /// <summary>
    /// Adds the control plane: the authority and its custody, enrollments, the tunnel's host and sessions, and the commands and queries Arc and Chronicle
    /// discover in this assembly. Register the authorization policy <see cref="ControlRoomPlane.Policy"/> with the host's rule for who may operate.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <param name="configure">Configures the plane, at least <see cref="ControlRoomPlaneOptions.Endpoint"/>.</param>
    /// <returns>The <see cref="IServiceCollection"/>, for chaining.</returns>
    public static IServiceCollection AddControlRoomPlane(this IServiceCollection services, Action<ControlRoomPlaneOptions> configure)
    {
        services
            .AddOptions<ControlRoomPlaneOptions>()
            .Configure(configure)
            .Validate(options => Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps, "The control room needs the public https address environments reach it at: set ControlRoomPlaneOptions.Endpoint.")
            .Validate(options => options.EnrollmentLifetime > TimeSpan.Zero && options.CertificateLifetime > TimeSpan.Zero, "The lifetimes of an enrollment and of a certificate must be more than zero.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddControlRoomHost();
        services.AddControlRoomEnrollment();
        services.TryAddSingleton<IControlRoomKeyStore>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ControlRoomPlaneOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.AuthorityDirectory))
            {
                return new FileControlRoomKeyStore(Path.Combine(options.AuthorityDirectory, options.AuthorityName));
            }

            var kubernetes = new Kubernetes(KubernetesClientConfiguration.InClusterConfig());
            var namespaceName = string.IsNullOrWhiteSpace(options.AuthorityNamespace)
                ? File.ReadAllText("/var/run/secrets/kubernetes.io/serviceaccount/namespace").Trim()
                : options.AuthorityNamespace;
            return new KubernetesControlRoomKeyStore(kubernetes, options.AuthorityName, namespaceName);
        });
        services.TryAddSingleton<IControlRoomEventStores, HostControlRoomEventStores>();
        services.TryAddSingleton<ControlRoomAuthority>();
        services.TryAddSingleton<IControlRoomAuthority>(serviceProvider => serviceProvider.GetRequiredService<ControlRoomAuthority>());
        services.TryAddSingleton<IControlRoomEnrollments, ControlRoomEnrollmentLedger>();
        services.TryAddSingleton<ControlRoomEnrollmentIssuer>();
        services.TryAddSingleton(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ControlRoomPlaneOptions>>().Value;
            return new ControlRoomAuthorityOptions(options.Endpoint, options.CertificateLifetime);
        });
        services.TryAddTransient<ControlRoomOperator>();
        services.TryAddSingleton<IControlRoomGrantLedger, ChronicleControlRoomGrantLedger>();
        services.TryAddSingleton<ControlRoomGrantSigner>();
        services.TryAddSingleton<ControlRoomChannelHub>();
        services.AddHostedService<ControlRoomGrantMirror>();
        services.AddTransient<IStartupFilter, ControlRoomListenerBoundary>();
        return services;
    }

    /// <summary>
    /// Maps the tunnel and the enrollment routes.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The <see cref="IEndpointRouteBuilder"/>, for chaining.</returns>
    public static IEndpointRouteBuilder MapControlRoomPlane(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControlRoomTunnel();
        endpoints.MapControlRoomEnrollment();
        return endpoints;
    }

    /// <summary>
    /// Listens for the tunnel on a port of its own, with the server certificate the authority issued and a request for the client's certificate. The
    /// ingress in front of it must pass TLS through, because the client certificate has to reach this process. The port answers the tunnel and the
    /// enrollment routes and nothing else, and those are answered on no other port.
    /// </summary>
    /// <param name="options">The Kestrel options.</param>
    /// <param name="port">The port.</param>
    /// <param name="services">The application's services.</param>
    public static void ListenControlRoomTunnel(this KestrelServerOptions options, int port, IServiceProvider services)
    {
        var authority = services.GetRequiredService<IControlRoomAuthority>();

        // The port is passed through TLS untouched, so no proxy that signs people in stands in front of it: only the control room is answered there.
        services.GetRequiredService<IOptions<ControlRoomPlaneOptions>>().Value.ListenerPort = port;
        options.ListenAnyIP(port, listen =>
        {
            listen.Protocols = HttpProtocols.Http1AndHttp2;
            listen.UseHttps(https =>
            {
                // TLS 1.3 only: in earlier versions the client's certificate, which says which environment it is, crosses the network unencrypted.
#pragma warning disable CA5398 // The tunnel is TLS 1.3 only by design, as its client is.
                https.SslProtocols = SslProtocols.Tls13;
#pragma warning restore CA5398
                https.ServerCertificateSelector = (_, _) => authority.GetSigningCertificate();

                // The certificate is asked for and not required here: the tunnel checks that it chains to the authority and that the environment is still allowed.
                https.ClientCertificateMode = ClientCertificateMode.AllowCertificate;
                https.ClientCertificateValidation = (_, _, _) => true;
            });
        });
    }
}
