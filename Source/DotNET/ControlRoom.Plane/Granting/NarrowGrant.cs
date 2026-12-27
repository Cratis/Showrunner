// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Reduces what a grant gives to a part of what it gave. It never adds.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="Environment">The environment it is for.</param>
/// <param name="Capabilities">What it gives from now on, each inside what it gave.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record NarrowGrant(string GrantId, string Environment, IEnumerable<ControlRoomGrantedCapability> Capabilities) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(GrantId);

    /// <summary>
    /// Gets whether a capability is inside what a grant gave: its name is covered by one that was granted, and so is its target.
    /// </summary>
    /// <param name="gave">What the grant gave.</param>
    /// <param name="wanted">What is wanted.</param>
    /// <returns><see langword="true"/> when it is inside.</returns>
    public static bool IsInside(IEnumerable<ControlRoomGrantedCapability> gave, ControlRoomGrantedCapability wanted) =>
        gave.Any(_ => ControlRoomCapabilities.Matches(_.Name, wanted.Name) && ControlRoomCapabilities.TargetMatches(_.Target, wanted.Target));

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="grant">The grant as the plane knows it.</param>
    /// <param name="signer">The <see cref="ControlRoomGrantSigner"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>The outcome, and the event that records it when it succeeded.</returns>
    public async Task<(ControlRoomGrantOutcome Outcome, EventForEventSourceId? Recorded)> Handle([LookUpBy(nameof(GrantId))] ControlRoomGrantView? grant, ControlRoomGrantSigner signer, ControlRoomOperator operators)
    {
        var audience = signer.AudienceOf(Environment);
        if (grant is null || audience is null)
        {
            return (new(false, "not-connected", GrantId), null);
        }

        var narrowed = Capabilities.ToList();
        var definition = new ControlRoomGrantDefinition(GrantId, audience, grant.HolderKind, grant.HolderId, grant.Actor, grant.OnBehalfOf, narrowed, grant.NotAfter, grant.IssuedAt, grant.IssuedBy, grant.ApprovedBy, grant.Reason);
        var outcome = await signer.Put(Environment, operators.Subject, grant.Actor, definition, CancellationToken.None);
        return (outcome, outcome.Succeeded ? new(new EventSourceId(GrantId), new ControlRoomGrantNarrowed(narrowed, operators.Subject)) : null);
    }
}

/// <summary>
/// Validates <see cref="NarrowGrant"/>.
/// </summary>
public class NarrowGrantValidator : CommandValidator<NarrowGrant>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NarrowGrantValidator"/> class.
    /// </summary>
    /// <param name="grant">The grant.</param>
    public NarrowGrantValidator([LookUpBy(nameof(NarrowGrant.GrantId))] ControlRoomGrantView? grant)
    {
        RuleFor(c => c.GrantId).Must(_ => grant?.State == ControlRoomGrantKinds.Active).WithMessage("The grant is not active.");
        RuleFor(c => c.Environment).Must(_ => grant is null || grant.Environment == _).WithMessage("The grant is for another environment.");
        RuleFor(c => c.Capabilities).NotEmpty().WithMessage("Keep at least one capability, or revoke the grant.");
        RuleForEach(c => c.Capabilities).Must(_ => grant is null || NarrowGrant.IsInside(grant.Capabilities, _)).WithMessage("Narrowing cannot give what the grant did not give.");
    }
}
