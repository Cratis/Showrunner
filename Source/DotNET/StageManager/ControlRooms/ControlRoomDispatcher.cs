// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Decides what an environment does with a request that arrived on the tunnel. The tunnel is typed operations only: a request is run when the operation
/// is known, the control room resource allows it, the grant is signed by the control plane for exactly this request, and what it acts on is in a namespace
/// the control room may act in. Anything else is answered with a stable error and changes nothing.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ControlRoomDispatcher(IControlRoomCluster cluster, TimeProvider timeProvider, ILogger<ControlRoomDispatcher> logger)
{
    /// <summary>
    /// Handles one request.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/> that holds the tunnel.</param>
    /// <param name="request">The request frame.</param>
    /// <param name="controlPlane">The certificate the control plane's tunnel presented, which the grant must be signed with.</param>
    /// <param name="version">The version of the operator, reported by <see cref="ControlRoomOperations.Status"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The frame that answers the request.</returns>
    public async Task<TunnelFrame> Handle(ControlRoom controlRoom, TunnelFrame request, X509Certificate2 controlPlane, string version, CancellationToken cancellationToken)
    {
        var operation = request.Operation;
        if (operation is not (ControlRoomOperations.Status or ControlRoomOperations.RestartDeployment))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.UnknownOperation, string.Empty);
        }

        if (!controlRoom.Spec.AllowedOperations.Contains(operation, StringComparer.Ordinal))
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NotAllowed, string.Empty);
        }

        RestartDeploymentRequest? restart = null;
        var target = string.Empty;
        if (operation == ControlRoomOperations.RestartDeployment)
        {
            restart = ControlRoomJson.Read<RestartDeploymentRequest>(request.Payload);
            if (restart is null || string.IsNullOrWhiteSpace(restart.Namespace) || string.IsNullOrWhiteSpace(restart.Name))
            {
                return Refuse(controlRoom, request, ControlRoomErrors.InvalidRequest, string.Empty);
            }

            target = restart.Namespace + "/" + restart.Name;
        }

        var grant = ControlRoomGrants.Verify(request.Grant, controlPlane, request.RequestId, operation, target, timeProvider.GetUtcNow());
        if (grant is null)
        {
            return Refuse(controlRoom, request, ControlRoomErrors.NoGrant, string.Empty);
        }

        var namespaces = ControlRoomNames.Namespaces(controlRoom);
        try
        {
            if (restart is not null)
            {
                if (!namespaces.Contains(restart.Namespace, StringComparer.Ordinal))
                {
                    return Refuse(controlRoom, request, ControlRoomErrors.NotAllowed, grant.Subject);
                }

                if (!await cluster.RestartDeployment(restart.Namespace, restart.Name, cancellationToken))
                {
                    return Refuse(controlRoom, request, ControlRoomErrors.Failed, grant.Subject);
                }

                Record(controlRoom, request, grant.Subject, "restarted " + target);
                return Answer(request, new { restarted = true });
            }

            var workloads = await cluster.ListWorkloads(namespaces, cancellationToken);
            Record(controlRoom, request, grant.Subject, "reported " + workloads.Count + " workloads");
            return Answer(request, new ControlRoomStatusAnswer(version, timeProvider.GetUtcNow(), workloads));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.OperationFailed(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, operation, exception);
            return Refuse(controlRoom, request, ControlRoomErrors.Failed, grant.Subject);
        }
    }

    static TunnelFrame Answer<T>(TunnelFrame request, T value) => new()
    {
        Kind = TunnelFrameKind.Response,
        RequestId = request.RequestId,
        Operation = request.Operation,
        Payload = ControlRoomJson.Write(value),
        Final = true
    };

    TunnelFrame Refuse(ControlRoom controlRoom, TunnelFrame request, string code, string subject)
    {
        Record(controlRoom, request, subject, "refused: " + code);
        return new() { Kind = TunnelFrameKind.Error, RequestId = request.RequestId, Operation = request.Operation, ErrorCode = code, Final = true };
    }

    void Record(ControlRoom controlRoom, TunnelFrame request, string subject, string outcome) =>
        logger.OperationRan(controlRoom.Metadata.NamespaceProperty, controlRoom.Metadata.Name, request.Operation, subject.Length == 0 ? "unknown" : subject, outcome);
}
