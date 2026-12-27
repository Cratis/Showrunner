// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What the control plane signs once to give a holder access to an environment, until the holder ends or a time. Stage Manager stores it as a
/// <c>ControlRoomGrant</c> resource and owns it from then on: every request refers to it by <see cref="Id"/> with a per-request proof
/// (<see cref="ControlRoomGrant"/>), and the environment checks the proof against this stored grant.
/// </summary>
/// <param name="Id">The id of the grant. It is the name of the resource in the environment.</param>
/// <param name="Audience">The identity of the environment the grant is for, as its certificate carries it.</param>
/// <param name="HolderKind">What the grant is bound to: <see cref="ControlRoomGrantKinds.Session"/>, <see cref="ControlRoomGrantKinds.Journey"/> or <see cref="ControlRoomGrantKinds.Person"/>.</param>
/// <param name="HolderId">The id of the session, journey or person.</param>
/// <param name="Actor">The agent or harness acting, such as <c>claude-code</c>. Empty when a person acts directly.</param>
/// <param name="OnBehalfOf">The person the work is done for.</param>
/// <param name="Capabilities">What the grant gives.</param>
/// <param name="NotAfter">When the grant ends, or null when it lasts as long as its holder.</param>
/// <param name="IssuedAt">When it was issued.</param>
/// <param name="IssuedBy">The person who decided to grant it.</param>
/// <param name="ApprovedBy">The second person, where the environment's policy asks for one. Empty otherwise.</param>
/// <param name="Reason">Why, in words for the people who own the environment.</param>
public record ControlRoomGrantDefinition(
    string Id,
    string Audience,
    string HolderKind,
    string HolderId,
    string Actor,
    string OnBehalfOf,
    IReadOnlyList<ControlRoomGrantedCapability> Capabilities,
    DateTimeOffset? NotAfter,
    DateTimeOffset IssuedAt,
    string IssuedBy,
    string ApprovedBy,
    string Reason)
{
    /// <summary>
    /// Gets a value indicating whether the grant lasts as long as its holder and not until a time.
    /// </summary>
    public bool WithHolder => NotAfter is null;

    /// <summary>
    /// Gets the capabilities of the grant that write.
    /// </summary>
    /// <returns>The write capabilities.</returns>
    public IEnumerable<ControlRoomGrantedCapability> WriteCapabilities() => Capabilities.Where(_ => ControlRoomCapabilities.IsWrite(_.Name));
}
