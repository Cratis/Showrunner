// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Gives an Understudy the identity it signs its requests with.
/// </summary>
public interface IStagedoorIdentities
{
    /// <summary>
    /// Gets the identity of an Understudy.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The identity, or null when it is not enrolled and has no code to enroll with.</returns>
    Task<StoredIdentity?> GetAsync(Understudy understudy, CancellationToken cancellationToken);

    /// <summary>
    /// Gets the identity of a route of the Understudy, enrolling it when it has none yet.
    /// </summary>
    /// <param name="understudy">The <see cref="Understudy"/>.</param>
    /// <param name="route">The route.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The identity, or null when it is not enrolled.</returns>
    Task<StoredIdentity?> GetAsync(Understudy understudy, UnderstudyStagedoorRoute route, CancellationToken cancellationToken);
}
