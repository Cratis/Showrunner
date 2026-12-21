// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Host;

internal static partial class ControlRoomHostLogging
{
    [LoggerMessage(LogLevel.Information, "The control room of environment {Environment} opened its tunnel as {Identity}")]
    internal static partial void Opened(this ILogger<ControlRoomTunnelService> logger, string environment, string identity);

    [LoggerMessage(LogLevel.Information, "The tunnel of environment {Environment} closed")]
    internal static partial void Closed(this ILogger<ControlRoomTunnelService> logger, string environment);

    [LoggerMessage(LogLevel.Warning, "A tunnel was refused: the caller presented no certificate that chains to the authority")]
    internal static partial void NoValidCertificate(this ILogger<ControlRoomTunnelService> logger);

    [LoggerMessage(LogLevel.Warning, "A tunnel was refused: the identity in the certificate is not one that may open a tunnel, as when its enrollment was revoked")]
    internal static partial void IdentityRefused(this ILogger<ControlRoomTunnelService> logger);

    [LoggerMessage(LogLevel.Warning, "The tunnel of environment {Environment} was closed because it did not say hello")]
    internal static partial void NoHello(this ILogger<ControlRoomTunnelService> logger, string environment);
}
