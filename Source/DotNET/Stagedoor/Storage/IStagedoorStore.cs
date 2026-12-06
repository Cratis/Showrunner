// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Storage;

/// <summary>
/// Where the authority keeps what it must remember. Direct keeps it as events in its own event store; <see cref="InMemoryStagedoorStore"/> keeps it in memory.
/// </summary>
public interface IStagedoorStore
{
    /// <summary>
    /// Gets the root, or null when none was made.
    /// </summary>
    /// <returns>The root.</returns>
    Task<RootRecord?> GetRoot();

    /// <summary>
    /// Keeps the root unless one exists already, so two writers cannot make two roots.
    /// </summary>
    /// <param name="root">The root.</param>
    /// <returns>True when it was kept, false when a root existed.</returns>
    Task<bool> TryCreateRoot(RootRecord root);

    /// <summary>
    /// Keeps an enrollment.
    /// </summary>
    /// <param name="enrollment">The enrollment.</param>
    /// <returns>A task.</returns>
    Task AddEnrollment(EnrollmentRecord enrollment);

    /// <summary>
    /// Finds an enrollment.
    /// </summary>
    /// <param name="id">The enrollment.</param>
    /// <returns>The enrollment, or null.</returns>
    Task<EnrollmentRecord?> FindEnrollment(Guid id);

    /// <summary>
    /// Lists the enrollments of an environment.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The enrollments.</returns>
    Task<IReadOnlyList<EnrollmentRecord>> ListEnrollments(Guid environment);

    /// <summary>
    /// Marks an enrollment redeemed, once, so a code cannot be used twice even by two callers at the same moment.
    /// </summary>
    /// <param name="id">The enrollment.</param>
    /// <returns>True for the one caller that redeemed it.</returns>
    Task<bool> TryRedeem(Guid id);

    /// <summary>
    /// Revokes an enrollment.
    /// </summary>
    /// <param name="id">The enrollment.</param>
    /// <returns>A task.</returns>
    Task RevokeEnrollment(Guid id);

    /// <summary>
    /// Keeps an issued certificate.
    /// </summary>
    /// <param name="issued">The certificate.</param>
    /// <returns>A task.</returns>
    Task AddIssued(IssuedRecord issued);

    /// <summary>
    /// Finds an issued certificate by serial.
    /// </summary>
    /// <param name="serial">The serial.</param>
    /// <returns>The certificate, or null.</returns>
    Task<IssuedRecord?> FindIssued(string serial);

    /// <summary>
    /// Lists the certificates of an environment.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The certificates.</returns>
    Task<IReadOnlyList<IssuedRecord>> ListIssued(Guid environment);

    /// <summary>
    /// Revokes a certificate.
    /// </summary>
    /// <param name="serial">The serial.</param>
    /// <returns>A task.</returns>
    Task RevokeIssued(string serial);
}
