// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Moves the end of a grant later, within the policy of the environment, which is asked again: it is given the grant as it should now be.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="Environment">The environment it is for.</param>
/// <param name="NotAfter">The new end.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record ExtendGrant(string GrantId, string Environment, DateTimeOffset NotAfter) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(GrantId);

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

        var definition = new ControlRoomGrantDefinition(GrantId, audience, grant.HolderKind, grant.HolderId, grant.Actor, grant.OnBehalfOf, [.. grant.Capabilities], NotAfter, grant.IssuedAt, grant.IssuedBy, grant.ApprovedBy, grant.Reason);
        var outcome = await signer.Put(Environment, operators.Subject, grant.Actor, definition, CancellationToken.None);
        return (outcome, outcome.Succeeded ? new(new EventSourceId(GrantId), new ControlRoomGrantExtended(NotAfter, operators.Subject)) : null);
    }
}

/// <summary>
/// Validates <see cref="ExtendGrant"/>.
/// </summary>
public class ExtendGrantValidator : CommandValidator<ExtendGrant>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExtendGrantValidator"/> class.
    /// </summary>
    /// <param name="grant">The grant.</param>
    public ExtendGrantValidator([LookUpBy(nameof(ExtendGrant.GrantId))] ControlRoomGrantView? grant)
    {
        RuleFor(c => c.GrantId).Must(_ => grant?.State == ControlRoomGrantKinds.Active).WithMessage("The grant is not active.");
        RuleFor(c => c.Environment).Must(_ => grant is null || grant.Environment == _).WithMessage("The grant is for another environment.");
        RuleFor(c => c.NotAfter).Must(_ => grant is null || grant.NotAfter is null || _ > grant.NotAfter).WithMessage("Move the end later, not earlier.");
    }
}
