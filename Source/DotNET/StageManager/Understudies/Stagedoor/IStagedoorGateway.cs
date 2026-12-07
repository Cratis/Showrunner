// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// The requests an Understudy makes to Cratis Direct, each signed with its identity.
/// </summary>
public interface IStagedoorGateway
{
    /// <summary>
    /// Sends a fact.
    /// </summary>
    /// <param name="identity">The identity to sign with.</param>
    /// <param name="fact">The fact.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when Direct has taken the fact.</returns>
    Task SendFactAsync(StoredIdentity identity, UnderstudyFact fact, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the files Direct is waiting for.
    /// </summary>
    /// <param name="identity">The identity to sign with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The requests.</returns>
    Task<IReadOnlyList<StagedoorRequest>> ReadRequestsAsync(StoredIdentity identity, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the public recovery certificate Cratis Direct holds for the environment.
    /// </summary>
    /// <param name="identity">The identity to sign with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The certificate in PEM form, or null when Cratis Direct holds none.</returns>
    Task<string?> ReadRecoveryCertificateAsync(StoredIdentity identity, CancellationToken cancellationToken);

    /// <summary>
    /// Sends the file of a request.
    /// </summary>
    /// <param name="identity">The identity to sign with.</param>
    /// <param name="requestId">The request.</param>
    /// <param name="content">The file.</param>
    /// <param name="length">Its size.</param>
    /// <param name="sha256">Its checksum, hex.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when Direct has the file.</returns>
    Task UploadAsync(StoredIdentity identity, string requestId, Stream content, long length, string sha256, CancellationToken cancellationToken);

    /// <summary>
    /// Tells Direct a request cannot be answered.
    /// </summary>
    /// <param name="identity">The identity to sign with.</param>
    /// <param name="requestId">The request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when Direct has been told.</returns>
    Task RefuseAsync(StoredIdentity identity, string requestId, CancellationToken cancellationToken);
}
