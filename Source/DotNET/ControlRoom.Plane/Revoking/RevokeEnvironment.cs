// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Revoking;

/// <summary>
/// Revokes an environment: its tunnel is closed, it is not allowed to connect again and its certificate is not renewed.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Reason">Why, in words for the people operating.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record RevokeEnvironment(string Environment, string Reason) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Environment);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <returns>The <see cref="ControlRoomEnvironmentRevoked"/> event.</returns>
    public ControlRoomEnvironmentRevoked Handle() => new(Reason);
}

/// <summary>
/// Validates <see cref="RevokeEnvironment"/>.
/// </summary>
public class RevokeEnvironmentValidator : CommandValidator<RevokeEnvironment>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RevokeEnvironmentValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment, or <see langword="null"/> when it is not known.</param>
    public RevokeEnvironmentValidator([LookUpBy(nameof(RevokeEnvironment.Environment))] ControlRoomEnvironment? environment)
    {
        RuleFor(c => c.Environment)
            .Must(_ => environment is not null)
            .WithMessage("The environment is not known.")
            .Must(_ => environment is not { State: ControlRoomEnvironmentState.Revoked })
            .WithMessage("The environment is already revoked.");
        RuleFor(c => c.Reason).NotEmpty().WithMessage("Say why, so the people who operate it can tell later.").MaximumLength(500).WithMessage("Keep the reason to 500 characters.");
    }
}
