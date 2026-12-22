// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Authority;
using Cratis.Showrunner.ControlRoom.Plane.Environments;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane.Enrolling;

/// <summary>
/// Makes the enrollment code of an environment. A host that creates connections itself, such as Cratis Direct, asks it for a bundle with the kernel's code
/// in it, so that one paste enrolls both.
/// </summary>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>.</param>
/// <param name="eventStores">Where the environments are recorded.</param>
/// <param name="options">The <see cref="ControlRoomPlaneOptions"/>.</param>
/// <param name="timeProvider">The clock.</param>
public class ControlRoomEnrollmentIssuer(IControlRoomAuthority authority, IControlRoomEventStores eventStores, IOptions<ControlRoomPlaneOptions> options, TimeProvider timeProvider)
{
    /// <summary>
    /// Makes an enrollment, without recording it. The caller appends the returned event to the environment's stream.
    /// </summary>
    /// <param name="environment">The environment, a lowercase DNS label.</param>
    /// <param name="label">What to call it.</param>
    /// <param name="kernelCode">The Chronicle federation code to carry in the bundle, or empty.</param>
    /// <returns>The event to append and what to show the person.</returns>
    public (ControlRoomEnrollmentCreated Created, IssuedEnrollment Issued) Make(string environment, string label, string? kernelCode)
    {
        var plane = options.Value;
        var secret = ControlRoomSecrets.New();
        var id = ControlRoomEnvironmentIds.NewEnrollmentId(environment);
        var expires = timeProvider.GetUtcNow() + plane.EnrollmentLifetime;
        var code = new ControlRoomEnrollmentCode(plane.Endpoint, ControlRoomChain.Fingerprint(authority.GetAuthority()), id, secret).Format();
        var bundle = new ControlRoomEnrollmentBundle(kernelCode?.Trim() ?? string.Empty, code, plane.Endpoint).Format();
        return (new(id, label, ControlRoomSecrets.Hash(secret), expires), new(bundle, expires));
    }

    /// <summary>
    /// Makes an enrollment and records it.
    /// </summary>
    /// <param name="environment">The environment, a lowercase DNS label.</param>
    /// <param name="label">What to call it.</param>
    /// <param name="kernelCode">The Chronicle federation code to carry in the bundle, or empty.</param>
    /// <returns>What to show the person, once.</returns>
    /// <exception cref="ArgumentException">The environment cannot be named so.</exception>
    /// <exception cref="InvalidOperationException">The enrollment was not recorded.</exception>
    public async Task<IssuedEnrollment> Issue(string environment, string label, string? kernelCode)
    {
        if (!ControlRoomEnvironmentIds.IsValid(environment))
        {
            throw new ArgumentException("An environment is named by a lowercase DNS label.", nameof(environment));
        }

        var (created, issued) = Make(environment, label, kernelCode);
        var eventStore = await eventStores.Get();
        var result = await eventStore.EventLog.Append(new EventSourceId(environment), created);
        return result.IsSuccess ? issued : throw new InvalidOperationException("The enrollment was not recorded, so it is not handed out.");
    }
}
