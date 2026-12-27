// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Gives a holder, such as an agent session, access to an environment. The control plane signs the grant and the environment stores it as a
/// <c>ControlRoomGrant</c> resource after its own policy has accepted it; only then is it recorded as issued. A write capability needs a person: a caller that is an agent is refused.
/// </summary>
/// <param name="GrantId">The id of the grant, chosen by the caller so that it can be refused or repeated safely. It becomes the name of the resource in the environment.</param>
/// <param name="Environment">The environment.</param>
/// <param name="HolderKind">session, journey or person.</param>
/// <param name="HolderId">The id of the session, journey or person that holds the grant.</param>
/// <param name="Actor">The agent acting, such as claude-code. Empty when a person acts directly.</param>
/// <param name="Capabilities">What it gives, as named in the catalogue or by a glob such as <c>chronicle.*</c>, with the target and limits of each.</param>
/// <param name="NotAfter">When it ends, or null when it lasts as long as its holder and the holder's end revokes it.</param>
/// <param name="Reason">Why, in words for the people who own the environment.</param>
/// <param name="ApprovedBy">The second person, where the environment's policy asks for one.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record IssueGrant(
    string GrantId,
    string Environment,
    string HolderKind,
    string HolderId,
    string Actor,
    IEnumerable<ControlRoomGrantedCapability> Capabilities,
    DateTimeOffset? NotAfter,
    string Reason,
    string ApprovedBy) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(GrantId);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="signer">The <see cref="ControlRoomGrantSigner"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
    /// <returns>The outcome, and the event that records it.</returns>
    public async Task<(ControlRoomGrantOutcome Outcome, EventForEventSourceId Recorded)> Handle(ControlRoomGrantSigner signer, ControlRoomOperator operators, TimeProvider timeProvider)
    {
        var capabilities = Capabilities.ToList();
        var actor = operators.IsAgent ? operators.Agent : Actor ?? string.Empty;
        var refusal = Refuse(signer, operators, capabilities, out var audience);
        if (refusal.Length > 0)
        {
            return (new(false, refusal, GrantId), new(new EventSourceId(GrantId), new ControlRoomGrantRefused(Environment, operators.Subject, actor, refusal)));
        }

        var definition = new ControlRoomGrantDefinition(GrantId, audience!, HolderKind, HolderId, actor, operators.Subject, capabilities, NotAfter, timeProvider.GetUtcNow(), operators.Subject, ApprovedBy ?? string.Empty, Reason);
        var outcome = await signer.Put(Environment, operators.Subject, actor, definition, CancellationToken.None);
        return outcome.Succeeded
            ? (outcome, new(new EventSourceId(GrantId), new ControlRoomGrantIssued(Environment, HolderKind, HolderId, actor, operators.Subject, capabilities, NotAfter is null, NotAfter ?? default, operators.Subject, ApprovedBy ?? string.Empty, Reason)))
            : (outcome, new(new EventSourceId(GrantId), new ControlRoomGrantRefused(Environment, operators.Subject, actor, outcome.ErrorCode)));
    }

    string Refuse(ControlRoomGrantSigner signer, ControlRoomOperator operators, List<ControlRoomGrantedCapability> capabilities, out string? audience)
    {
        audience = signer.AudienceOf(Environment);
        if (audience is null)
        {
            return "not-connected";
        }

        // Writing is a person's decision. The environment checks it too, and does not take this check for granted.
        return operators.IsAgent && capabilities.Exists(_ => ControlRoomCapabilities.IsWrite(_.Name)) ? ControlRoomErrors.WriteNeedsPerson : string.Empty;
    }
}

/// <summary>
/// Validates <see cref="IssueGrant"/>.
/// </summary>
public class IssueGrantValidator : CommandValidator<IssueGrant>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IssueGrantValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="existing">A grant that already has the id, which makes the command a repeat.</param>
    public IssueGrantValidator([LookUpBy(nameof(IssueGrant.Environment))] ControlRoomEnvironment? environment, [LookUpBy(nameof(IssueGrant.GrantId))] Granting.ControlRoomGrantView? existing)
    {
        RuleFor(c => c.Environment).Must(_ => environment is { State: ControlRoomEnvironmentState.Enrolled }).WithMessage("The environment is not enrolled.");
        RuleFor(c => c.GrantId).Must(ControlRoomEnvironmentIds.IsValid).WithMessage("Give the grant an id of lowercase letters, digits and dashes.").Must(_ => existing is null).WithMessage("There is a grant with that id already.");
        RuleFor(c => c.HolderKind).Must(_ => ControlRoomGrantKinds.Holders.Contains(_, StringComparer.Ordinal)).WithMessage("The holder is a session, a journey or a person.");
        RuleFor(c => c.HolderId).NotEmpty().WithMessage("Name the session, journey or person that holds the grant.").MaximumLength(200).WithMessage("Keep the holder id to 200 characters.");
        RuleFor(c => c.Reason).NotEmpty().WithMessage("Say why, so the people who own the environment can tell later.").MaximumLength(500).WithMessage("Keep the reason to 500 characters.");
        RuleFor(c => c.Capabilities).NotEmpty().WithMessage("Say what the grant gives.");
        RuleForEach(c => c.Capabilities).Must(_ => ControlRoomCapabilities.IsKnown(_.Name)).WithMessage("That is not a capability. Use the names in describe.");
        RuleFor(c => c.NotAfter).Must(_ => _ is null || _ > DateTimeOffset.UtcNow).WithMessage("The end of the grant is in the past.");
    }
}
