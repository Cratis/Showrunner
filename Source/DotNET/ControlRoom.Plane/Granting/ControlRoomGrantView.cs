// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// A grant as the control plane knows it: what it gives, to whom and what has happened to it. It mirrors the <c>ControlRoomGrant</c> resource of the environment,
/// which is the one that decides; when the environment says something different, the plane takes its word (see <see cref="ControlRoomGrantMirror"/>).
/// </summary>
/// <param name="Id">The id of the grant.</param>
/// <param name="Environment">The environment.</param>
/// <param name="HolderKind">session, journey or person.</param>
/// <param name="HolderId">The id of the holder.</param>
/// <param name="Actor">The agent acting, or empty.</param>
/// <param name="OnBehalfOf">The person the work is for.</param>
/// <param name="Capabilities">What it gives.</param>
/// <param name="NotAfter">When it ends, or null when it lasts as long as its holder.</param>
/// <param name="IssuedAt">When it was issued.</param>
/// <param name="IssuedBy">Who decided.</param>
/// <param name="ApprovedBy">The second person, or empty.</param>
/// <param name="Reason">Why.</param>
/// <param name="State">Active, Revoked or Expired.</param>
/// <param name="WriteRevoked">Whether only its write capabilities were revoked.</param>
/// <param name="RevokedBy">plane, environment, holder or expiry, once it is revoked.</param>
/// <param name="LastUsed">When a request last ran under it.</param>
[ReadModel]
public record ControlRoomGrantView(
    string Id,
    string Environment,
    string HolderKind,
    string HolderId,
    string Actor,
    string OnBehalfOf,
    IEnumerable<ControlRoomGrantedCapability> Capabilities,
    DateTimeOffset? NotAfter,
    DateTimeOffset IssuedAt,
    string IssuedBy,
    string ApprovedBy,
    string Reason,
    string State,
    bool WriteRevoked,
    string RevokedBy,
    DateTimeOffset? LastUsed)
{
    /// <summary>
    /// Gets the grants that are active, live, optionally of one environment.
    /// </summary>
    /// <param name="readModels">The read models.</param>
    /// <param name="environment">The environment, or empty for all.</param>
    /// <returns>The active grants.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static ISubject<IEnumerable<ControlRoomGrantView>> ActiveGrants(IReadModels readModels, string? environment = null)
    {
        var active = readModels.Observe<ControlRoomGrantView>(_ => _.State == ControlRoomGrantKinds.Active && (string.IsNullOrEmpty(environment) || _.Environment == environment))
            .Select(grants => (IEnumerable<ControlRoomGrantView>)[.. grants.OrderBy(_ => _.IssuedAt)]);
        return Subject.Create<IEnumerable<ControlRoomGrantView>>(Observer.Create<IEnumerable<ControlRoomGrantView>>(_ => { }), active);
    }

    /// <summary>
    /// Reduces a grant being issued.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The grant so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The grant, active.</returns>
    public static ControlRoomGrantView Reduce(ControlRoomGrantIssued @event, ControlRoomGrantView? current, EventContext context) =>
        new(
            context.EventSourceId.Value,
            @event.Environment,
            @event.HolderKind,
            @event.HolderId,
            @event.Actor,
            @event.OnBehalfOf,
            @event.Capabilities,
            @event.WithHolder ? null : @event.NotAfter,
            context.Occurred,
            @event.IssuedBy,
            @event.ApprovedBy,
            @event.Reason,
            ControlRoomGrantKinds.Active,
            false,
            string.Empty,
            null);

    /// <summary>
    /// Reduces the end of a grant being moved.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The grant so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The grant with its new end.</returns>
    public static ControlRoomGrantView Reduce(ControlRoomGrantExtended @event, ControlRoomGrantView? current, EventContext context) =>
        current! with { NotAfter = @event.NotAfter };

    /// <summary>
    /// Reduces a grant being narrowed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The grant so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The grant with what it gives now.</returns>
    public static ControlRoomGrantView Reduce(ControlRoomGrantNarrowed @event, ControlRoomGrantView? current, EventContext context) =>
        current! with { Capabilities = @event.Capabilities };

    /// <summary>
    /// Reduces a grant being revoked.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The grant so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The grant, revoked, or with only write revoked.</returns>
    public static ControlRoomGrantView Reduce(ControlRoomGrantRevoked @event, ControlRoomGrantView? current, EventContext context)
    {
        return string.Equals(@event.Scope, "write", StringComparison.Ordinal)
            ? current! with { WriteRevoked = true, RevokedBy = @event.RevokedBy }
            : current! with { State = string.Equals(@event.RevokedBy, "expiry", StringComparison.Ordinal) ? ControlRoomGrantKinds.Expired : ControlRoomGrantKinds.Revoked, RevokedBy = @event.RevokedBy };
    }

    /// <summary>
    /// Reduces a request that ran under a grant.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The grant so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The grant with when it was last used.</returns>
    public static ControlRoomGrantView Reduce(ControlRoomAccessAudited @event, ControlRoomGrantView? current, EventContext context) =>
        @event.Succeeded && current is not null ? current with { LastUsed = context.Occurred } : current!;
}
