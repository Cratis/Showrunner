// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Runs an operation in an environment under a grant. The request carries a proof that names the grant, the person and the agent; the environment checks
/// it against the grant it holds, redacts and bounds the answer, and audits it. This records the plane's side of the audit.
/// </summary>
/// <param name="GrantId">The grant the request runs under.</param>
/// <param name="Environment">The environment.</param>
/// <param name="Operation">One of <see cref="ControlRoomOperations"/>, such as <c>pods.logs</c>.</param>
/// <param name="Target">What it acts on, as <c>namespace/name</c>. Empty to let the plane work it out from the payload.</param>
/// <param name="Payload">The JSON request of the operation, as <c>describe</c> gives its schema. Empty when it takes none.</param>
/// <param name="Session">The id of the session the request is made in.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record RunInGrant(string GrantId, string Environment, string Operation, string Target, string Payload, string Session) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(GrantId);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="sessions">The <see cref="IControlRoomSessions"/>.</param>
    /// <param name="operators">The <see cref="ControlRoomOperator"/>.</param>
    /// <returns>The answer, and the event that audits the request.</returns>
    public async Task<(ControlRoomRunOutcome Outcome, EventForEventSourceId Audited)> Handle(IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        var payload = Encoding.UTF8.GetBytes(Payload ?? string.Empty);
        var target = string.IsNullOrEmpty(Target) ? ControlRoomTargets.Of(Operation, payload) ?? string.Empty : Target;
        var actor = operators.Agent;
        var answer = await sessions.Send(Environment, new ControlRoomRequest(operators.Subject, Operation, target, payload) { GrantId = GrantId, Actor = actor, Session = Session ?? string.Empty }, CancellationToken.None);
        var text = answer.Succeeded ? Encoding.UTF8.GetString(answer.Payload.Span) : string.Empty;
        return (new(answer.Succeeded, answer.ErrorCode, text), new(new EventSourceId(GrantId), new ControlRoomAccessAudited(Environment, operators.Subject, actor, Session ?? string.Empty, Operation, target, answer.Succeeded, answer.ErrorCode, answer.Payload.Length)));
    }
}

/// <summary>
/// What running an operation under a grant came to.
/// </summary>
/// <param name="Succeeded">Whether the environment ran it.</param>
/// <param name="ErrorCode">The stable code of the refusal, or empty.</param>
/// <param name="Answer">The JSON answer of the operation, already redacted and bounded by the environment.</param>
public record ControlRoomRunOutcome(bool Succeeded, string ErrorCode, string Answer);

/// <summary>
/// Validates <see cref="RunInGrant"/>.
/// </summary>
public class RunInGrantValidator : CommandValidator<RunInGrant>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RunInGrantValidator"/> class.
    /// </summary>
    /// <param name="grant">The grant.</param>
    public RunInGrantValidator([LookUpBy(nameof(RunInGrant.GrantId))] ControlRoomGrantView? grant)
    {
        RuleFor(c => c.GrantId).Must(_ => grant?.State == ControlRoomGrantKinds.Active).WithMessage("The grant is not active.");
        RuleFor(c => c.Environment).Must(_ => grant is null || grant.Environment == _).WithMessage("The grant is for another environment.");
        RuleFor(c => c.Operation).Must(_ => ControlRoomOperations.All.Contains(_, StringComparer.Ordinal)).WithMessage("That is not an operation.");
        RuleFor(c => c.Payload).MaximumLength(64 * 1024).WithMessage("The request is too large.");
    }
}
