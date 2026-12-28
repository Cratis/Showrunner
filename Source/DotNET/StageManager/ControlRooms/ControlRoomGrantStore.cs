// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using Cratis.Showrunner.ControlRoom;
using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Keeps the grants of an environment: the resources, what happens when one is accepted, used or revoked, and the memory of which proofs were run.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="registry">The <see cref="ControlRoomGrantRegistry"/>.</param>
/// <param name="reporter">The <see cref="ControlRoomGrantReporter"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomGrantStore(IControlRoomCluster cluster, ControlRoomGrantRegistry registry, ControlRoomGrantReporter reporter, TimeProvider timeProvider)
{
    const int MaximumSeenProofs = 2000;
    const int MaximumRevokeStatusAttempts = 3;

    /// <summary>
    /// Gets the key a control room is known by when reporting.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(ControlRoom controlRoom) => controlRoom.Metadata.NamespaceProperty + "/" + controlRoom.Metadata.Name;

    /// <summary>
    /// Gets a grant of a control room.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="id">The id of the grant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The resource, or null when the control room holds none by that id.</returns>
    public async Task<ControlRoomGrantResource?> Get(ControlRoom controlRoom, string id, CancellationToken cancellationToken)
    {
        if (!ControlRoomSpecValidator.IsName(id))
        {
            return null;
        }

        var grant = await cluster.GetGrant(controlRoom.Metadata.NamespaceProperty, id, cancellationToken);
        return grant is not null && string.Equals(grant.Spec.ControlRoomRef, controlRoom.Metadata.Name, StringComparison.Ordinal) ? grant : null;
    }

    /// <summary>
    /// Lists the grants of a control room.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The grants.</returns>
    public async Task<IReadOnlyList<ControlRoomGrantResource>> List(ControlRoom controlRoom, CancellationToken cancellationToken) =>
        [.. (await cluster.ListGrants(controlRoom.Metadata.NamespaceProperty, cancellationToken)).Where(_ => string.Equals(_.Spec.ControlRoomRef, controlRoom.Metadata.Name, StringComparison.Ordinal))];

    /// <summary>
    /// Accepts a grant the control plane signed: it is checked against the policy, and the environment keeps it as a resource before it is good for anything.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="definition">The grant, as it was verified.</param>
    /// <param name="signature">The signed text.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The error code of the refusal, or empty when the grant was accepted.</returns>
    public async Task<string> Put(ControlRoom controlRoom, ControlRoomGrantDefinition definition, string signature, CancellationToken cancellationToken)
    {
        if (!ControlRoomSpecValidator.IsName(definition.Id))
        {
            return ControlRoomErrors.InvalidRequest;
        }

        var now = timeProvider.GetUtcNow();
        var all = await List(controlRoom, cancellationToken);
        var existing = all.FirstOrDefault(_ => _.Metadata.Name == definition.Id);
        if (existing is not null && ControlRoomGrantMapping.ToRecord(existing).State != ControlRoomGrantKinds.Active)
        {
            return ControlRoomErrors.GrantRevoked;
        }

        if (registry.WasRevoked(ControlRoomGrantRegistry.KeyOf(controlRoom.Metadata.NamespaceProperty, definition.Id)))
        {
            return ControlRoomErrors.GrantRevoked;
        }

        var otherActive = all.Count(_ => _.Metadata.Name != definition.Id && ControlRoomGrantMapping.ToRecord(_).State == ControlRoomGrantKinds.Active);
        var refusal = ControlRoomPolicy.Admit(controlRoom.Spec, definition, otherActive, now);
        if (refusal.Length > 0)
        {
            return refusal;
        }

        var resource = new ControlRoomGrantResource
        {
            ApiVersion = new ControlRoomGrantResource().ApiVersion,
            Kind = "ControlRoomGrant",
            Metadata = new() { Name = definition.Id, NamespaceProperty = controlRoom.Metadata.NamespaceProperty },
            Status = new() { State = ControlRoomGrantKinds.Active }
        };
        ControlRoomGrantMapping.Fill(resource, controlRoom.Metadata.Name, definition, signature);
        var saved = await cluster.SaveGrant(resource, controlRoom, cancellationToken);

        // The status is the environment's to keep: a grant that was just stored is Active, and what the plane mirrors is this.
        if (saved.Status is null || string.IsNullOrEmpty(saved.Status.State))
        {
            saved.Status = new() { State = ControlRoomGrantKinds.Active };
            await cluster.UpdateGrantStatus(saved, cancellationToken);
        }

        Report(controlRoom, saved, "plane");
        return string.Empty;
    }

    /// <summary>
    /// Revokes a grant, or only its write capabilities. A whole revoke stops work before deleting the resource and what was minted for it. A write-only revoke stops writes once its status is stored.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="id">The id of the grant.</param>
    /// <param name="writeOnly">Whether to revoke only write.</param>
    /// <param name="by">Who revoked it: plane, environment, holder or expiry.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when the grant was revoked, including when it disappeared during a whole revoke.</returns>
    public async Task<bool> Revoke(ControlRoom controlRoom, string id, bool writeOnly, string by, CancellationToken cancellationToken)
    {
        var grant = await Get(controlRoom, id, cancellationToken);
        if (grant is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }

        var key = ControlRoomGrantRegistry.KeyOf(controlRoom.Metadata.NamespaceProperty, id);
        if (!writeOnly)
        {
            // Refuse new work and stop what is running without waiting for the cluster to accept the change.
            registry.Revoked(key);
            registry.Cancel(key, false);
        }

        var updated = await RevokeStatus(controlRoom, grant, writeOnly, cancellationToken);
        if (updated is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!writeOnly)
            {
                Report(controlRoom, grant, by);
            }

            return !writeOnly;
        }

        if (writeOnly)
        {
            registry.Cancel(key, true);
            Report(controlRoom, updated, by);
        }
        else
        {
            Report(controlRoom, updated, by);
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await cluster.DeleteGrant(updated, cancellationToken);
            }
            catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                // The grant is already gone.
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return true;
    }

    /// <summary>
    /// Notes that a grant was deleted from outside, for example by its owner with kubectl: what runs under it stops, and the control plane is told.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="grant">The grant that is gone.</param>
    public void Deleted(ControlRoom controlRoom, ControlRoomGrantResource grant)
    {
        var key = ControlRoomGrantRegistry.KeyOf(grant.Metadata.NamespaceProperty, grant.Metadata.Name);
        var ours = registry.WasRevoked(key);
        registry.Revoked(key);
        registry.Cancel(key, false);
        if (!ours)
        {
            grant.Status ??= new();
            grant.Status.State = ControlRoomGrantKinds.Revoked;
            Report(controlRoom, grant, "environment");
        }
    }

    /// <summary>
    /// Records that a request ran under a grant, and keeps its proof from being run again.
    /// </summary>
    /// <param name="grant">The grant.</param>
    /// <param name="requestId">The id of the request.</param>
    /// <param name="proofExpiresAt">When the proof stops being good.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns><see langword="false"/> when the proof was already run.</returns>
    public async Task<bool> RememberProof(ControlRoomGrantResource grant, string requestId, DateTimeOffset proofExpiresAt, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        grant.Status ??= new();
        lock (grant.Status)
        {
            foreach (var expired in grant.Status.SeenProofs.Where(_ => _.Value <= now).Select(_ => _.Key).ToArray())
            {
                grant.Status.SeenProofs.Remove(expired);
            }

            // Proofs live minutes, so a grant with more than this seen is being flooded and nothing more is run until they have expired.
            if (grant.Status.SeenProofs.ContainsKey(requestId) || grant.Status.SeenProofs.Count >= MaximumSeenProofs)
            {
                return false;
            }

            grant.Status.SeenProofs[requestId] = proofExpiresAt;
            grant.Status.LastUsed = now;
        }

        await cluster.UpdateGrantStatus(grant, cancellationToken);
        return true;
    }

    /// <summary>
    /// Reports a grant's state to the control plane.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="grant">The grant.</param>
    /// <param name="by">What caused it.</param>
    public void Report(ControlRoom controlRoom, ControlRoomGrantResource grant, string by) =>
        reporter.Report(KeyOf(controlRoom), ControlRoomGrantMapping.ToState(ControlRoomGrantMapping.ToRecord(grant), by));

    async Task<ControlRoomGrantResource?> RevokeStatus(ControlRoom controlRoom, ControlRoomGrantResource grant, bool writeOnly, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            grant.Status ??= new();
            if (writeOnly)
            {
                grant.Status.WriteRevoked = true;
            }
            else
            {
                grant.Status.State = ControlRoomGrantKinds.Revoked;
            }

            try
            {
                await cluster.UpdateGrantStatus(grant, cancellationToken);
                return grant;
            }
            catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.Conflict)
            {
                if (attempt == MaximumRevokeStatusAttempts)
                {
                    if (writeOnly)
                    {
                        throw;
                    }

                    // Deletion still completes a whole revoke; a write-only revoke depends on status.
                    return grant;
                }

                var latest = await Get(controlRoom, grant.Metadata.Name, cancellationToken);
                if (latest is null)
                {
                    return null;
                }

                grant = latest;
            }
        }
    }
}
