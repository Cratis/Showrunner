// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating;

/// <summary>
/// Asks an environment to restart one deployment, through its tunnel. The environment runs it only when the request carries a grant signed for exactly
/// this request, the operation is allowed there and the namespace is one it manages. What came of it is recorded, whichever way it went.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Namespace">The namespace of the deployment.</param>
/// <param name="Deployment">The deployment.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record RestartWorkload(string Environment, string Namespace, string Deployment) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Environment);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="sessions">The tunnels that are open.</param>
    /// <param name="operators">The person asking.</param>
    /// <returns>What the environment answered, and the event that records it.</returns>
    public async Task<(RestartOutcome Outcome, EventForEventSourceId Requested)> Handle(IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        var payload = ControlRoomJson.Write(new RestartDeploymentRequest(Namespace, Deployment));
        var answer = await sessions.Send(Environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.RestartDeployment, Namespace + "/" + Deployment, payload), CancellationToken.None);
        var outcome = new RestartOutcome(answer.Succeeded, answer.ErrorCode);
        return (outcome, new(new EventSourceId(Environment), new ControlRoomWorkloadRestartRequested(Namespace, Deployment, operators.Subject, answer.Succeeded, answer.ErrorCode)));
    }

    /// <summary>
    /// Whether a value can name a namespace or a deployment.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    public static bool IsName(string? value) => value is { Length: > 0 and <= 253 } && char.IsAsciiLetterOrDigit(value[0]) && char.IsAsciiLetterOrDigit(value[^1]) && value.All(_ => char.IsAsciiLetterOrDigit(_) || _ is '-' or '.') && value.All(_ => !char.IsAsciiLetterUpper(_));
}

/// <summary>
/// What an environment answered to a restart.
/// </summary>
/// <param name="Succeeded">Whether it restarted the deployment.</param>
/// <param name="ErrorCode">Why not, when it did not: <c>not-connected</c>, <c>timeout</c>, or the environment's own refusal.</param>
public record RestartOutcome(bool Succeeded, string ErrorCode);

/// <summary>
/// Validates <see cref="RestartWorkload"/>.
/// </summary>
public class RestartWorkloadValidator : CommandValidator<RestartWorkload>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RestartWorkloadValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment, or <see langword="null"/> when it is not known.</param>
    public RestartWorkloadValidator([LookUpBy(nameof(RestartWorkload.Environment))] ControlRoomEnvironment? environment)
    {
        RuleFor(c => c.Environment).Must(_ => environment is { State: ControlRoomEnvironmentState.Enrolled }).WithMessage("The environment is not enrolled.");
        RuleFor(c => c.Namespace).Must(RestartWorkload.IsName).WithMessage("Name the namespace.");
        RuleFor(c => c.Deployment).Must(RestartWorkload.IsName).WithMessage("Name the deployment.");
    }
}
