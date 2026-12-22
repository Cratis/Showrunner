// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What a control room tells the log. Never a code, a key or a certificate.
/// </summary>
internal static partial class ControlRoomLogMessages
{
    [LoggerMessage(LogLevel.Information, "ControlRoom reconciliation and tunnels are disabled in this operator")]
    internal static partial void ControlRoomsDisabled(this ILogger logger);

    [LoggerMessage(LogLevel.Information, "The control room {Namespace}/{ControlRoom} redeemed its enrollment as {Identity}")]
    internal static partial void Redeemed(this ILogger logger, string @namespace, string controlRoom, string identity);

    [LoggerMessage(LogLevel.Warning, "The control room {Namespace}/{ControlRoom} could not redeem its enrollment code")]
    internal static partial void RedemptionFailed(this ILogger logger, string @namespace, string controlRoom);

    [LoggerMessage(LogLevel.Information, "The control room {Namespace}/{ControlRoom} renewed its certificate")]
    internal static partial void Renewed(this ILogger logger, string @namespace, string controlRoom);

    [LoggerMessage(LogLevel.Warning, "The control room {Namespace}/{ControlRoom} could not renew its certificate and keeps the one it has")]
    internal static partial void RenewalFailed(this ILogger logger, string @namespace, string controlRoom);

    [LoggerMessage(LogLevel.Information, "The control room {Namespace}/{ControlRoom} opened its tunnel to the control plane")]
    internal static partial void TunnelOpened(this ILogger logger, string @namespace, string controlRoom);

    [LoggerMessage(LogLevel.Warning, "The tunnel of control room {Namespace}/{ControlRoom} closed: {Reason}")]
    internal static partial void TunnelClosed(this ILogger logger, string @namespace, string controlRoom, string reason);

    [LoggerMessage(LogLevel.Information, "Control room {Namespace}/{ControlRoom} ran {Operation} for {Subject}: {Outcome}")]
    internal static partial void OperationRan(this ILogger logger, string @namespace, string controlRoom, string operation, string subject, string outcome);

    [LoggerMessage(LogLevel.Error, "Control room {Namespace}/{ControlRoom} failed to run {Operation}")]
    internal static partial void OperationFailed(this ILogger logger, string @namespace, string controlRoom, string operation, Exception exception);

    [LoggerMessage(LogLevel.Warning, "The control rooms could not be listed")]
    internal static partial void ListingFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Reconciling control room {Namespace}/{ControlRoom} failed")]
    internal static partial void ReconciliationFailed(this ILogger logger, string @namespace, string controlRoom, Exception exception);
}
