// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Chronicle.EventSequences;
using Cratis.Showrunner.ControlRoom.Plane.Environments;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling;

/// <summary>
/// Makes the enrollment code of an environment, to paste where the environment is connected. The code is shown once.
/// </summary>
/// <param name="Environment">The environment, a lowercase DNS label that is also its identity in its certificate.</param>
/// <param name="Label">What to call it.</param>
/// <param name="KernelCode">A Chronicle federation code to carry in the same bundle, so that one paste enrolls both; empty for the control room only. It is a secret, so it is left out of what is recorded about the command.</param>
[Command]
[Authorize(Policy = ControlRoomPlane.Policy)]
public record CreateEnrollment(string Environment, string Label, [property: NotAudited][NotAudited] string? KernelCode) : ICanProvideEventSourceId
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Environment);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="issuer">The <see cref="ControlRoomEnrollmentIssuer"/>.</param>
    /// <returns>The bundle to show, and the event that records the enrollment.</returns>
    public (IssuedEnrollment Issued, EventForEventSourceId Created) Handle(ControlRoomEnrollmentIssuer issuer)
    {
        var (created, issued) = issuer.Make(Environment, Label, KernelCode);
        return (issued, new(new EventSourceId(Environment), created));
    }
}

/// <summary>
/// Validates <see cref="CreateEnrollment"/>.
/// </summary>
public class CreateEnrollmentValidator : CommandValidator<CreateEnrollment>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateEnrollmentValidator"/> class.
    /// </summary>
    /// <param name="environment">The environment, or <see langword="null"/> when it is not known yet.</param>
    public CreateEnrollmentValidator([LookUpBy(nameof(CreateEnrollment.Environment))] ControlRoomEnvironment? environment)
    {
        RuleFor(c => c.Environment)
            .Must(ControlRoomEnvironmentIds.IsValid)
            .WithMessage("Name the environment with lowercase letters, digits and dashes, at most 63 characters.")
            .Must(_ => environment is not { State: ControlRoomEnvironmentState.Enrolled })
            .WithMessage("The environment is enrolled. Revoke it before it is enrolled again.");
        RuleFor(c => c.Label).NotEmpty().WithMessage("Say what the environment is called.").MaximumLength(100).WithMessage("Keep the name to 100 characters.");
        RuleFor(c => c.KernelCode).MaximumLength(4096).WithMessage("That is not a Chronicle code.").When(c => c.KernelCode is not null);
    }
}
