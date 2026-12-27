// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Events;

/// <summary>
/// A person gave a holder access to an environment, and the environment stored the grant. The event source is the id of the grant.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="HolderKind">session, journey or person.</param>
/// <param name="HolderId">The id of the session, journey or person.</param>
/// <param name="Actor">The agent acting, or empty.</param>
/// <param name="OnBehalfOf">An opaque id of the person the work is for.</param>
/// <param name="Capabilities">What it gives.</param>
/// <param name="WithHolder">Whether it lasts as long as its holder, with no end of its own.</param>
/// <param name="NotAfter">When it ends. Ignored when it lasts as long as its holder.</param>
/// <param name="IssuedBy">An opaque id of the person who decided.</param>
/// <param name="ApprovedBy">An opaque id of the second person, or empty.</param>
/// <param name="Reason">Why.</param>
[EventType]
public record ControlRoomGrantIssued(
    string Environment,
    string HolderKind,
    string HolderId,
    string Actor,
    string OnBehalfOf,
    IEnumerable<ControlRoomGrantedCapability> Capabilities,
    bool WithHolder,
    DateTimeOffset NotAfter,
    string IssuedBy,
    string ApprovedBy,
    string Reason);
