// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Checks one request against the grant it runs under. The environment does this on every request: the proof must name the grant, the grant must
/// be active and inside its time, and the capability and target must be inside what it gives. Nothing here keeps state, so the same check gives the
/// same answer in the environment, in the plane and in a spec.
/// </summary>
public static class ControlRoomGrantAdmission
{
    /// <summary>
    /// Checks a request.
    /// </summary>
    /// <param name="record">The grant as the environment holds it, or null when it holds none by that id.</param>
    /// <param name="proof">The per-request proof the request carries.</param>
    /// <param name="capability">The capability the request is run under.</param>
    /// <param name="target">What the request acts on, or empty.</param>
    /// <param name="now">The time.</param>
    /// <returns>The <see cref="ControlRoomGrantDecision"/>.</returns>
    public static ControlRoomGrantDecision Check(ControlRoomGrantRecord? record, ControlRoomGrant proof, string capability, string target, DateTimeOffset now)
    {
        var active = CheckActive(record, proof, now);
        if (!active.Allowed)
        {
            return active;
        }

        var definition = record!.Definition;
        var named = definition.Capabilities.Where(_ => ControlRoomCapabilities.Matches(_.Name, capability)).ToList();
        if (named.Count == 0)
        {
            return new(ControlRoomErrors.CapabilityNotGranted);
        }

        // Write can be revoked on its own while reading goes on.
        if (record.WriteRevoked && ControlRoomCapabilities.IsWrite(capability))
        {
            return new(ControlRoomErrors.GrantRevoked);
        }

        var granted = named.FirstOrDefault(_ => ControlRoomCapabilities.TargetMatches(_.Target, target));
        return granted is null ? new(ControlRoomErrors.TargetNotGranted) : new(string.Empty, granted);
    }

    /// <summary>
    /// Checks only that the grant is held, is the one the proof names, is active and has not run past its end. That is all an operation needs that is open to every holder, such as <c>describe</c>.
    /// </summary>
    /// <param name="record">The grant as the environment holds it, or null when it holds none by that id.</param>
    /// <param name="proof">The per-request proof the request carries.</param>
    /// <param name="now">The time.</param>
    /// <returns>The <see cref="ControlRoomGrantDecision"/>.</returns>
    public static ControlRoomGrantDecision CheckActive(ControlRoomGrantRecord? record, ControlRoomGrant proof, DateTimeOffset now)
    {
        if (record is null)
        {
            return new(ControlRoomErrors.GrantNotFound);
        }

        var definition = record.Definition;
        if (!string.Equals(proof.GrantId, definition.Id, StringComparison.Ordinal))
        {
            return new(ControlRoomErrors.GrantMismatch);
        }

        if (record.State == ControlRoomGrantKinds.Revoked)
        {
            return new(ControlRoomErrors.GrantRevoked);
        }

        return record.State == ControlRoomGrantKinds.Expired || (definition.NotAfter is { } end && end <= now)
            ? new(ControlRoomErrors.GrantExpired)
            : new(string.Empty);
    }
}
