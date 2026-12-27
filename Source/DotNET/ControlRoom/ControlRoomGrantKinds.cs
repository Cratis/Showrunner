// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The kinds of holder a grant can be bound to, and the states a grant can be in.
/// </summary>
public static class ControlRoomGrantKinds
{
    /// <summary>The grant lives as long as an agent session.</summary>
    public const string Session = "session";

    /// <summary>The grant lives as long as a journey.</summary>
    public const string Journey = "journey";

    /// <summary>The grant is held by a person.</summary>
    public const string Person = "person";

    /// <summary>The grant can be used.</summary>
    public const string Active = "Active";

    /// <summary>The grant was revoked, by the plane, by the owner with kubectl, or because its holder ended.</summary>
    public const string Revoked = "Revoked";

    /// <summary>The grant ran past its end.</summary>
    public const string Expired = "Expired";

    /// <summary>Every kind of holder.</summary>
    public static readonly IReadOnlyList<string> Holders = [Session, Journey, Person];
}
