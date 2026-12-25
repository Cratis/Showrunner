// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Operating;

/// <summary>
/// Deletes the evicted pods of a namespace in an environment.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Namespace">The namespace.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record DeleteEvictedPodsInEnvironment(string Environment, string Namespace) : ICanProvideEventSourceId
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
        var request = new DeleteEvictedPodsRequest(Namespace);
        var answer = await sessions.Send(Environment, new ControlRoomRequest(operators.Subject, ControlRoomOperations.DeleteEvictedPods, Namespace, ControlRoomJson.Write(request)), CancellationToken.None);
        return (new RestartOutcome(answer.Succeeded, answer.ErrorCode), new(new EventSourceId(Environment), new ControlRoomRemedyRequested(ControlRoomOperations.DeleteEvictedPods, Namespace, operators.Subject, answer.Succeeded, answer.ErrorCode)));
    }
}

/// <summary>
/// Validates <see cref="DeleteEvictedPodsInEnvironment"/>.
/// </summary>
public class DeleteEvictedPodsInEnvironmentValidator : CommandValidator<DeleteEvictedPodsInEnvironment>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteEvictedPodsInEnvironmentValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment.</param>
    public DeleteEvictedPodsInEnvironmentValidator([LookUpBy(nameof(DeleteEvictedPodsInEnvironment.Environment))] ControlRoomEnvironment? environment)
    {
        RuleFor(c => c.Environment).Must(_ => environment is { State: ControlRoomEnvironmentState.Enrolled }).WithMessage("The environment is not enrolled.");
        RuleFor(c => c.Namespace).Must(RestartWorkload.IsName).WithMessage("Name the namespace.");
    }
}
