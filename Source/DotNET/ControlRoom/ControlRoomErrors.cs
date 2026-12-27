// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The stable codes of the errors an environment answers a request with.
/// </summary>
public static class ControlRoomErrors
{
    /// <summary>The operation is not one the environment knows.</summary>
    public const string UnknownOperation = "unknown-operation";

    /// <summary>The control room resource does not allow the operation.</summary>
    public const string NotAllowed = "not-allowed";

    /// <summary>The request has no valid grant: unsigned, expired, signed by someone else or for another request.</summary>
    public const string NoGrant = "no-grant";

    /// <summary>The request could not be read.</summary>
    public const string InvalidRequest = "invalid-request";

    /// <summary>The operation was tried and failed.</summary>
    public const string Failed = "failed";

    /// <summary>The request id was already run. A grant is good for one delivery of its request.</summary>
    public const string Replayed = "replayed";

    /// <summary>The grant the request names is not held by this environment.</summary>
    public const string GrantNotFound = "grant-not-found";

    /// <summary>The grant the request names was revoked.</summary>
    public const string GrantRevoked = "grant-revoked";

    /// <summary>The grant the request names has ended.</summary>
    public const string GrantExpired = "grant-expired";

    /// <summary>The proof names another grant than the one it was made for, or the grant is for another environment.</summary>
    public const string GrantMismatch = "grant-mismatch";

    /// <summary>The grant does not give the capability the request needs.</summary>
    public const string CapabilityNotGranted = "capability-not-granted";

    /// <summary>The grant gives the capability, but not on what the request acts on.</summary>
    public const string TargetNotGranted = "target-not-granted";

    /// <summary>The environment's policy does not allow the grant, or the capability in it, or its length.</summary>
    public const string PolicyDenied = "policy-denied";

    /// <summary>A write capability was asked for by something other than a person.</summary>
    public const string WriteNeedsPerson = "write-needs-person";

    /// <summary>The grant has too many requests running, or has used its bandwidth.</summary>
    public const string TooManyRequests = "too-many-requests";

    /// <summary>The channel was closed, because its grant was revoked or ended, or its holder went away.</summary>
    public const string ChannelClosed = "channel-closed";

    /// <summary>The request was refused by a limit of the grant, such as the documents a write may affect.</summary>
    public const string LimitExceeded = "limit-exceeded";

    /// <summary>The control plane cancelled the request.</summary>
    public const string Cancelled = "cancelled";
}
