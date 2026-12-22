// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// An environment the control room operates: what was recorded about it, and whether it is connected now. Being connected is an observation of the
/// tunnel, never an event, so it is added when the environment is read.
/// </summary>
/// <param name="Id">The environment.</param>
/// <param name="Label">What it is called.</param>
/// <param name="State">Where it is in its enrollment.</param>
/// <param name="EnrollmentExpiresAt">When its code stops being redeemable, while it is pending.</param>
/// <param name="EnrolledAt">When it redeemed its code.</param>
/// <param name="CertificateNotAfter">When its latest certificate stops being valid.</param>
/// <param name="CertificateSerial">The serial of its latest certificate.</param>
/// <param name="RevokedAt">When it was revoked.</param>
/// <param name="RevokedReason">Why it was revoked.</param>
/// <param name="LastRestartAt">When a workload in it was last asked to restart.</param>
/// <param name="Connected">Whether its tunnel is open now.</param>
/// <param name="ConnectedAt">When the open tunnel was opened.</param>
/// <param name="LastSeen">When it was last heard from.</param>
/// <param name="Version">The version of its control room, as it said when it connected.</param>
[ReadModel]
public record ControlRoomEnvironment(
    string Id,
    string Label,
    ControlRoomEnvironmentState State,
    DateTimeOffset? EnrollmentExpiresAt,
    DateTimeOffset? EnrolledAt,
    DateTimeOffset? CertificateNotAfter,
    string CertificateSerial,
    DateTimeOffset? RevokedAt,
    string RevokedReason,
    DateTimeOffset? LastRestartAt,
    bool Connected,
    DateTimeOffset? ConnectedAt,
    DateTimeOffset? LastSeen,
    string Version)
{
    static readonly TimeSpan _refresh = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Observes every environment with whether it is connected. It changes when something is recorded, when a tunnel opens or closes, and every few
    /// seconds so that when it was last heard from stays current.
    /// </summary>
    /// <param name="readModels">The read models.</param>
    /// <param name="sessions">The tunnels that are open.</param>
    /// <returns>The environments.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static ISubject<IEnumerable<ControlRoomEnvironment>> Overview(IReadModels readModels, IControlRoomSessions sessions)
    {
        var recorded = readModels.Observe<ControlRoomEnvironment>(_ => true);
        var changes = Observable.Merge(
            Observable.FromEvent<Action<ControlRoomSessionInfo>, Unit>(handler => _ => handler(Unit.Default), handler => sessions.Connected += handler, handler => sessions.Connected -= handler),
            Observable.FromEvent<Action<ControlRoomSessionInfo>, Unit>(handler => _ => handler(Unit.Default), handler => sessions.Disconnected += handler, handler => sessions.Disconnected -= handler),
            Observable.Interval(_refresh).Select(_ => Unit.Default)).StartWith(Unit.Default);

        var overview = recorded.CombineLatest(changes, (environments, _) => (IEnumerable<ControlRoomEnvironment>)[.. environments.OrderBy(_ => _.Label, StringComparer.OrdinalIgnoreCase).Select(_ => ControlRoomEnvironmentOverlay.Connect(_, sessions))]);
        return Subject.Create<IEnumerable<ControlRoomEnvironment>>(Observer.Create<IEnumerable<ControlRoomEnvironment>>(_ => { }, recorded.OnError, recorded.OnCompleted), overview);
    }

    /// <summary>
    /// Reduces the enrollment being created.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The environment so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The environment, pending again.</returns>
    public static ControlRoomEnvironment Reduce(ControlRoomEnrollmentCreated @event, ControlRoomEnvironment? current, EventContext context) =>
        (current ?? ControlRoomEnvironmentOverlay.New(context)) with { Label = @event.Label, State = ControlRoomEnvironmentState.Pending, EnrollmentExpiresAt = @event.ExpiresAt, RevokedAt = null, RevokedReason = string.Empty };

    /// <summary>
    /// Reduces the enrollment being redeemed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The environment so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The environment, enrolled.</returns>
    public static ControlRoomEnvironment Reduce(ControlRoomEnrollmentRedeemed @event, ControlRoomEnvironment? current, EventContext context) =>
        (current ?? ControlRoomEnvironmentOverlay.New(context)) with { State = ControlRoomEnvironmentState.Enrolled, EnrolledAt = context.Occurred, EnrollmentExpiresAt = null };

    /// <summary>
    /// Reduces a certificate being issued.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The environment so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The environment with its latest certificate.</returns>
    public static ControlRoomEnvironment Reduce(ControlRoomCertificateIssued @event, ControlRoomEnvironment? current, EventContext context) =>
        (current ?? ControlRoomEnvironmentOverlay.New(context)) with { CertificateSerial = @event.Serial, CertificateNotAfter = @event.NotAfter };

    /// <summary>
    /// Reduces the environment being revoked.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The environment so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The environment, revoked.</returns>
    public static ControlRoomEnvironment Reduce(ControlRoomEnvironmentRevoked @event, ControlRoomEnvironment? current, EventContext context) =>
        (current ?? ControlRoomEnvironmentOverlay.New(context)) with { State = ControlRoomEnvironmentState.Revoked, RevokedAt = context.Occurred, RevokedReason = @event.Reason };

    /// <summary>
    /// Reduces a restart being requested.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The environment so far.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The environment with when a restart was last asked for.</returns>
    public static ControlRoomEnvironment Reduce(ControlRoomWorkloadRestartRequested @event, ControlRoomEnvironment? current, EventContext context) =>
        (current ?? ControlRoomEnvironmentOverlay.New(context)) with { LastRestartAt = context.Occurred };
}
