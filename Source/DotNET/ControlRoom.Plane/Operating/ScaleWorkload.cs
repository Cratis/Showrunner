// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating;

/// <summary>
/// Sets the replicas of a deployment in an environment.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Namespace">The namespace of the deployment.</param>
/// <param name="Deployment">The deployment.</param>
/// <param name="Replicas">The replicas wanted.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record ScaleWorkload(string Environment, string Namespace, string Deployment, int Replicas) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Environment);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="sessions">The sessions.</param>
    /// <param name="operators">The operator.</param>
    /// <returns>The outcome and the event.</returns>
    public async Task<(RestartOutcome Outcome, EventForEventSourceId Requested)> Handle(IControlRoomSessions sessions, ControlRoomOperator operators)
    {
        var request = new ScaleDeploymentRequest(Namespace, Deployment, Replicas);
        var answer = await sessions.Send(Environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.ScaleDeployment, request.Target(), ControlRoomJson.Write(request)), CancellationToken.None);
        return (new RestartOutcome(answer.Succeeded, answer.ErrorCode), new(new EventSourceId(Environment), new ControlRoomRemedyRequested(ControlRoomOperations.ScaleDeployment, request.Target(), operators.Subject, answer.Succeeded, answer.ErrorCode)));
    }
}

/// <summary>
/// Validates <see cref="ScaleWorkload"/>.
/// </summary>
public class ScaleWorkloadValidator : CommandValidator<ScaleWorkload>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScaleWorkloadValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment.</param>
    public ScaleWorkloadValidator([LookUpBy(nameof(ScaleWorkload.Environment))] ControlRoomEnvironment? environment)
    {
        RuleFor(c => c.Environment).Must(_ => environment is { State: ControlRoomEnvironmentState.Enrolled }).WithMessage("The environment is not enrolled.");
        RuleFor(c => c.Namespace).Must(RestartWorkload.IsName).WithMessage("Name the namespace.");
        RuleFor(c => c.Deployment).Must(RestartWorkload.IsName).WithMessage("Name the deployment.");
        RuleFor(c => c.Replicas).InclusiveBetween(0, ScaleDeploymentRequest.MaximumReplicas).WithMessage("Ask for 0 to 20 replicas.");
    }
}
