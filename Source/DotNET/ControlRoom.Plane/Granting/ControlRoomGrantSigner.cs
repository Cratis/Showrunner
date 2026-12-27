// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// Signs a grant and has an environment store it. Issuing, extending and narrowing are the same act: the environment is given the whole grant as it should now be.
/// </summary>
/// <param name="sessions">The <see cref="IControlRoomSessions"/>.</param>
/// <param name="authority">The <see cref="IControlRoomAuthority"/>, whose certificate signs.</param>
public class ControlRoomGrantSigner(IControlRoomSessions sessions, IControlRoomAuthority authority)
{
    /// <summary>
    /// Gets the identity the environment is known by in its certificate, which a grant for it names as its audience.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The identity, or null when it is not connected.</returns>
    public string? AudienceOf(string environment) => sessions.Get(environment)?.Identity;

    /// <summary>
    /// Signs a grant and asks the environment to store it.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="subject">The person the request is made for.</param>
    /// <param name="actor">The agent acting, or empty.</param>
    /// <param name="definition">The grant, with its audience.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The outcome.</returns>
    public async Task<ControlRoomGrantOutcome> Put(string environment, string subject, string actor, ControlRoomGrantDefinition definition, CancellationToken cancellationToken)
    {
        var signed = ControlRoomGrants.SignDefinition(definition, authority.GetSigningCertificate());
        var payload = ControlRoomJson.Write(new ControlRoomPutGrant(signed));
        var answer = await sessions.Send(environment, new ControlRoomRequest(subject, ControlRoomOperations.PutGrant, definition.Id, payload) { Actor = actor }, cancellationToken);
        return new(answer.Succeeded, answer.ErrorCode, definition.Id);
    }

    /// <summary>
    /// Asks an environment to revoke a grant, or only its write capabilities.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="subject">The person the request is made for.</param>
    /// <param name="grantId">The grant.</param>
    /// <param name="writeOnly">Whether to revoke only write.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The outcome.</returns>
    public async Task<ControlRoomGrantOutcome> Revoke(string environment, string subject, string grantId, bool writeOnly, CancellationToken cancellationToken)
    {
        var payload = ControlRoomJson.Write(new ControlRoomRevokeGrantRequest(grantId, writeOnly));
        var answer = await sessions.Send(environment, new ControlRoomRequest(subject, ControlRoomOperations.RevokeGrant, grantId, payload), cancellationToken);
        return new(answer.Succeeded, answer.ErrorCode, grantId);
    }
}
