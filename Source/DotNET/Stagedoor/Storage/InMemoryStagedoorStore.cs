// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace Cratis.Showrunner.Stagedoor.Storage;

/// <summary>
/// An <see cref="IStagedoorStore"/> that keeps everything in memory. For specs and development; nothing survives a restart.
/// </summary>
public sealed class InMemoryStagedoorStore : IStagedoorStore
{
    readonly Lock _lock = new();
    readonly ConcurrentDictionary<Guid, EnrollmentRecord> _enrollments = new();
    readonly ConcurrentDictionary<string, IssuedRecord> _issued = new(StringComparer.OrdinalIgnoreCase);
    RootRecord? _root;

    /// <inheritdoc/>
    public Task<RootRecord?> GetRoot()
    {
        lock (_lock)
        {
            return Task.FromResult(_root);
        }
    }

    /// <inheritdoc/>
    public Task<bool> TryCreateRoot(RootRecord root)
    {
        lock (_lock)
        {
            if (_root is not null)
            {
                return Task.FromResult(false);
            }

            _root = root;
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc/>
    public Task AddEnrollment(EnrollmentRecord enrollment)
    {
        _enrollments[enrollment.Id] = enrollment;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<EnrollmentRecord?> FindEnrollment(Guid id) => Task.FromResult(_enrollments.GetValueOrDefault(id));

    /// <inheritdoc/>
    public Task<IReadOnlyList<EnrollmentRecord>> ListEnrollments(Guid environment) =>
        Task.FromResult<IReadOnlyList<EnrollmentRecord>>([.. _enrollments.Values.Where(enrollment => enrollment.Environment == environment)]);

    /// <inheritdoc/>
    public Task<bool> TryRedeem(Guid id)
    {
        lock (_lock)
        {
            if (!_enrollments.TryGetValue(id, out var enrollment) || enrollment.Redeemed)
            {
                return Task.FromResult(false);
            }

            _enrollments[id] = enrollment with { Redeemed = true };
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc/>
    public Task RevokeEnrollment(Guid id)
    {
        lock (_lock)
        {
            if (_enrollments.TryGetValue(id, out var enrollment))
            {
                _enrollments[id] = enrollment with { Revoked = true };
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task AddIssued(IssuedRecord issued)
    {
        _issued[issued.Serial] = issued;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IssuedRecord?> FindIssued(string serial) => Task.FromResult(_issued.GetValueOrDefault(serial));

    /// <inheritdoc/>
    public Task<IReadOnlyList<IssuedRecord>> ListIssued(Guid environment) =>
        Task.FromResult<IReadOnlyList<IssuedRecord>>([.. _issued.Values.Where(issued => issued.Environment == environment)]);

    /// <inheritdoc/>
    public Task RevokeIssued(string serial)
    {
        lock (_lock)
        {
            if (_issued.TryGetValue(serial, out var issued))
            {
                _issued[serial] = issued with { Revoked = true };
            }
        }

        return Task.CompletedTask;
    }
}
