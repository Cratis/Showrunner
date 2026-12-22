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

    /// <summary>The control plane cancelled the request.</summary>
    public const string Cancelled = "cancelled";
}
