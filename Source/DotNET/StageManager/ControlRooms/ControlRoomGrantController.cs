// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Reconciles a <see cref="ControlRoomGrantResource"/>: ends it when its time has come, reports its state to the control plane, and when it is
/// deleted by its owner, stops everything that ran under it at once. The grant is the environment's, so this is where the environment keeps hold of it.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="store">The <see cref="ControlRoomGrantStore"/>.</param>
/// <param name="registry">The <see cref="ControlRoomGrantRegistry"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomGrantController(IControlRoomCluster cluster, ControlRoomGrantStore store, ControlRoomGrantRegistry registry, TimeProvider timeProvider, ILogger<ControlRoomGrantController> logger) : IEntityController<ControlRoomGrantResource>
{
    static readonly TimeSpan _whenSettled = TimeSpan.FromMinutes(1);

    /// <inheritdoc/>
    public async Task<ReconciliationResult<ControlRoomGrantResource>> ReconcileAsync(ControlRoomGrantResource entity, CancellationToken cancellationToken)
    {
        try
        {
            var controlRoom = await Find(entity, cancellationToken);
            if (controlRoom is null)
            {
                return ReconciliationResult<ControlRoomGrantResource>.Success(entity, _whenSettled);
            }

            var status = entity.Status ??= new();
            var state = ControlRoomGrantMapping.ToRecord(entity).State;
            var now = timeProvider.GetUtcNow();

            // Removing the resource is how a grant is revoked, so one that says Revoked is on its way out and nothing more runs under it.
            if (state == ControlRoomGrantKinds.Revoked)
            {
                registry.Revoked(ControlRoomGrantRegistry.KeyOf(entity.Metadata.NamespaceProperty, entity.Metadata.Name));
                registry.Cancel(ControlRoomGrantRegistry.KeyOf(entity.Metadata.NamespaceProperty, entity.Metadata.Name), false);
                return ReconciliationResult<ControlRoomGrantResource>.Success(entity, TimeSpan.FromSeconds(5));
            }

            if (state == ControlRoomGrantKinds.Active && entity.Spec.NotAfter is { } end && end <= now)
            {
                status.State = ControlRoomGrantKinds.Expired;
                registry.Cancel(ControlRoomGrantRegistry.KeyOf(entity.Metadata.NamespaceProperty, entity.Metadata.Name), false);
                state = status.State;
                store.Report(controlRoom, entity, "expiry");
                status.Reported = state;
                await cluster.UpdateGrantStatus(entity, cancellationToken);
                return ReconciliationResult<ControlRoomGrantResource>.Success(entity, _whenSettled);
            }

            if (!string.Equals(status.Reported, state, StringComparison.Ordinal))
            {
                store.Report(controlRoom, entity, "environment");
                status.Reported = state;
                await cluster.UpdateGrantStatus(entity, cancellationToken);
            }

            var wait = entity.Spec.NotAfter is { } until && until > now && until - now < _whenSettled ? until - now : _whenSettled;
            return ReconciliationResult<ControlRoomGrantResource>.Success(entity, wait);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.ReconciliationFailed(entity.Metadata.NamespaceProperty, entity.Metadata.Name, exception);
            return ReconciliationResult<ControlRoomGrantResource>.Failure(entity, "Reconciliation failed. See the operator log.", exception, TimeSpan.FromSeconds(30));
        }
    }

    /// <inheritdoc/>
    public async Task<ReconciliationResult<ControlRoomGrantResource>> DeletedAsync(ControlRoomGrantResource entity, CancellationToken cancellationToken)
    {
        // A deletion with kubectl takes effect at once: what ran under the grant stops, and the control plane is told it was revoked.
        var controlRoom = await Find(entity, cancellationToken);
        if (controlRoom is not null)
        {
            store.Deleted(controlRoom, entity);
        }
        else
        {
            registry.Revoked(ControlRoomGrantRegistry.KeyOf(entity.Metadata.NamespaceProperty, entity.Metadata.Name));
            registry.Cancel(ControlRoomGrantRegistry.KeyOf(entity.Metadata.NamespaceProperty, entity.Metadata.Name), false);
        }

        return ReconciliationResult<ControlRoomGrantResource>.Success(entity);
    }

    async Task<ControlRoom?> Find(ControlRoomGrantResource grant, CancellationToken cancellationToken) =>
        (await cluster.ListControlRooms(cancellationToken)).FirstOrDefault(_ =>
            _.Metadata.NamespaceProperty == grant.Metadata.NamespaceProperty && _.Metadata.Name == grant.Spec.ControlRoomRef);
}
