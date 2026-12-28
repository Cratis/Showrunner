// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Revokes a grant, or only its write capabilities. The environment deletes the resource, which stops what runs under it and removes what was minted for it.
/// A grant whose holder ended is revoked with this too, by the consumer that knows it ended.
/// </summary>
/// <param name="GrantId">The grant.</param>
/// <param name="Environment">The environment it is for.</param>
/// <param name="WriteOnly">Whether to revoke only its write capabilities and let reading go on.</param>
/// <param name="Reason">Why.</param>
/// <param name="HolderEnded">Whether the holder (the session or journey) ended, which is recorded as the cause.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record RevokeGrant(string GrantId, string Environment, bool WriteOnly, string Reason, bool HolderEnded = false) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(GrantId);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="signer">The <see cref="ControlRoomGrantSigner"/>.</param>
    /// <param name="operators">The <see cref="Environments.ControlRoomOperator"/>.</param>
    /// <returns>The outcome, and the event that records it.</returns>
    public async Task<(ControlRoomGrantOutcome Outcome, EventForEventSourceId Recorded)> Handle(ControlRoomGrantSigner signer, Environments.ControlRoomOperator operators)
    {
        var outcome = await signer.Revoke(Environment, operators.Subject, GrantId, WriteOnly, CancellationToken.None);

        // An environment that is away cannot be told, and the plane still records the revocation: the grant is refused when it comes back,
        // because the environment sends every grant it holds when its tunnel opens and the plane revokes again what it still holds.
        return (outcome, new(new EventSourceId(GrantId), new ControlRoomGrantRevoked(WriteOnly ? "write" : "all", HolderEnded ? "holder" : "plane", Reason)));
    }
}

/// <summary>
/// Validates <see cref="RevokeGrant"/>.
/// </summary>
public class RevokeGrantValidator : CommandValidator<RevokeGrant>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RevokeGrantValidator"/> class.
    /// </summary>
    /// <param name="grant">The grant.</param>
    public RevokeGrantValidator([LookUpBy(nameof(RevokeGrant.GrantId))] ControlRoomGrantView? grant)
    {
        RuleFor(c => c.GrantId).Must(_ => grant is not null).WithMessage("The grant is not known.");
        RuleFor(c => c.Environment).Must(_ => grant is null || grant.Environment == _).WithMessage("The grant is for another environment.");
        RuleFor(c => c).Must(_ => grant is null || (grant.State == ControlRoomGrantKinds.Active && !(grant.WriteRevoked && _.WriteOnly))).WithMessage("The grant is not active.");
        RuleFor(c => c.Reason).NotEmpty().WithMessage("Say why.").MaximumLength(500).WithMessage("Keep the reason to 500 characters.");
    }
}
