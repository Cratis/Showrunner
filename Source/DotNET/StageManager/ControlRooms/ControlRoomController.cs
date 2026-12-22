// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Resources;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Reconciles a <see cref="ControlRoom"/>: gives it its certificate and reports whether it is enrolled and connected. The tunnel itself is kept by
/// <see cref="ControlRoomTunnels"/>, which opens it as soon as the certificate is there.
/// </summary>
/// <param name="enrollments">The <see cref="ControlRoomEnrollments"/>.</param>
/// <param name="tunnels">The <see cref="ControlRoomTunnels"/>.</param>
/// <param name="options">The <see cref="ControlRoomOptions"/>.</param>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomController(
    ControlRoomEnrollments enrollments,
    ControlRoomTunnels tunnels,
    ControlRoomOptions options,
    IControlRoomCluster cluster,
    TimeProvider timeProvider,
    ILogger<ControlRoomController> logger) : IEntityController<ControlRoom>
{
    static readonly TimeSpan _whileWaiting = TimeSpan.FromSeconds(30);
    static readonly TimeSpan _whenSettled = TimeSpan.FromMinutes(1);

    /// <inheritdoc/>
    public async Task<ReconciliationResult<ControlRoom>> ReconcileAsync(ControlRoom entity, CancellationToken cancellationToken)
    {
        try
        {
            var now = timeProvider.GetUtcNow();
            var status = entity.Status ??= new();
            if (!options.Enabled)
            {
                status.Conditions = [];
                Set(status, ControlRoomConditions.SpecValid, true, "Disabled", "Control rooms are turned off in this operator. Set controlRooms.enabled in the chart to use them.", now);
                status.Connected = false;
                await cluster.UpdateStatus(entity, cancellationToken);
                return ReconciliationResult<ControlRoom>.Success(entity, _whenSettled);
            }

            var problem = Validate(entity.Spec);
            status.Conditions = [];
            Set(status, ControlRoomConditions.SpecValid, problem is null, problem is null ? "Valid" : "Invalid", problem ?? string.Empty, now);
            if (problem is not null)
            {
                status.Connected = false;
                await cluster.UpdateStatus(entity, cancellationToken);
                return ReconciliationResult<ControlRoom>.Success(entity, _whileWaiting);
            }

            var state = await enrollments.Ensure(entity, cancellationToken);
            Set(status, ControlRoomConditions.Enrolled, state.Enrolled, state.Enrolled ? "Enrolled" : state.Reason, state.Message, now);
            status.Identity = state.Credentials?.Identity ?? string.Empty;
            status.CertificateNotAfter = state.Credentials?.NotAfter;

            var connected = state.Enrolled && tunnels.IsConnected(entity);
            status.Connected = connected;
            if (connected)
            {
                status.LastConnected = now;
            }

            Set(status, ControlRoomConditions.Connected, connected, connected ? "Connected" : "NotConnected", connected ? string.Empty : "The tunnel to the control plane is not open.", now);
            await cluster.UpdateStatus(entity, cancellationToken);
            return ReconciliationResult<ControlRoom>.Success(entity, connected ? _whenSettled : _whileWaiting);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.ReconciliationFailed(entity.Metadata.NamespaceProperty, entity.Metadata.Name, exception);
            return ReconciliationResult<ControlRoom>.Failure(entity, "Reconciliation failed. See the operator log.", exception, _whileWaiting);
        }
    }

    /// <inheritdoc/>
    public Task<ReconciliationResult<ControlRoom>> DeletedAsync(ControlRoom entity, CancellationToken cancellationToken)
    {
        tunnels.Forget(entity);
        return Task.FromResult(ReconciliationResult<ControlRoom>.Success(entity));
    }

    static string? Validate(ControlRoomSpec spec)
    {
        if (!string.IsNullOrWhiteSpace(spec.Endpoint) && (!Uri.TryCreate(spec.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps))
        {
            return "The endpoint must be an https address.";
        }

        var unknown = spec.AllowedOperations.FirstOrDefault(_ => _ is not (Cratis.Showrunner.ControlRoom.ControlRoomOperations.Status or Cratis.Showrunner.ControlRoom.ControlRoomOperations.RestartDeployment));
        return unknown is null ? null : $"'{unknown}' is not an operation.";
    }

    static void Set(ControlRoomStatus status, string type, bool ok, string reason, string message, DateTimeOffset now) =>
        status.Conditions.Add(new ResourceCondition
        {
            Type = type,
            Status = ok ? "True" : "False",
            Reason = reason,
            Message = message,
            LastTransitionTime = now
        });
}
