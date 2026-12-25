// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane;

/// <summary>
/// Keeps the tunnel's port to the control room. The port is reached from the internet with TLS passed through, so nothing that signs people in stands
/// in front of it: the rest of the application must not be answered there, and the control room's routes must not be answered on the ports a proxy fronts.
/// </summary>
/// <param name="options">The <see cref="ControlRoomPlaneOptions"/>, whose listener port draws the line. Zero leaves the line to the host.</param>
public class ControlRoomListenerBoundary(IOptions<ControlRoomPlaneOptions> options) : IStartupFilter
{
    /// <summary>
    /// The path the tunnel's gRPC service answers at.
    /// </summary>
    public const string TunnelPrefix = "/cratis.showrunner.controlroom.Tunnel/";

    /// <summary>
    /// The path the enrollment routes answer at.
    /// </summary>
    public const string EnrollmentPrefix = "/federation/enrollment/";

    /// <summary>
    /// Whether a request may be served: the control room's routes only on its port, and nothing else there.
    /// </summary>
    /// <param name="listenerPort">The port the tunnel listens on, or zero when the host draws the line itself.</param>
    /// <param name="localPort">The port the request arrived on.</param>
    /// <param name="path">The path asked for.</param>
    /// <returns><see langword="true"/> when it may.</returns>
    public static bool RequestIsAllowed(int listenerPort, int localPort, PathString path) =>
        listenerPort <= 0 || IsControlRoom(path) == (localPort == listenerPort);

    /// <summary>
    /// Whether a path is one of the control room's, whatever its casing: routing does not tell the casings apart either.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsControlRoom(PathString path) =>
        path.Value?.StartsWith(TunnelPrefix, StringComparison.OrdinalIgnoreCase) == true || path.Value?.StartsWith(EnrollmentPrefix, StringComparison.OrdinalIgnoreCase) == true;

    /// <inheritdoc/>
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, following) =>
        {
            if (!RequestIsAllowed(options.Value.ListenerPort, context.Connection.LocalPort, context.Request.Path))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await following(context);
        });
        next(app);
    };
}
