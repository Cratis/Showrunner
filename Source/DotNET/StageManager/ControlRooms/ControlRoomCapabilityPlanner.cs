// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Reads the operations that came with grants and capabilities: <c>describe</c>, the grant operations, and the typed reads of pods, logs and events.
/// Every answer that carries text passes through redaction and a byte cap before it is handed back.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="store">The <see cref="ControlRoomGrantStore"/>.</param>
/// <param name="describer">The <see cref="ControlRoomDescriber"/>.</param>
public class ControlRoomCapabilityPlanner(IControlRoomCluster cluster, ControlRoomGrantStore store, ControlRoomDescriber describer)
{
    /// <summary>
    /// Plans an operation.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="request">The request.</param>
    /// <param name="controlPlane">The certificate of the control plane, which signed the grants it sends.</param>
    /// <param name="identity">The identity of this environment.</param>
    /// <param name="version">The version of the operator.</param>
    /// <returns>The plan, or null when the operation is not one of these or its payload is not valid.</returns>
    internal PlannedOperation? Plan(ControlRoom controlRoom, TunnelFrame request, X509Certificate2 controlPlane, string? identity, string version)
    {
        switch (request.Operation)
        {
            case ControlRoomOperations.Describe:
                return new(string.Empty, string.Empty, async (reach, token) => (true, await describer.Describe(controlRoom, version, token), "described the environment"));

            case ControlRoomOperations.PutGrant:
                var put = ControlRoomJson.Read<ControlRoomPutGrant>(request.Payload);
                var definition = put is null ? null : ControlRoomGrants.VerifyDefinition(put.SignedGrant, controlPlane, identity);
                return definition is null
                    ? null
                    : new(definition.Id, string.Empty, async (reach, token) =>
                    {
                        var refusal = await store.Put(controlRoom, definition, put!.SignedGrant, token);
                        return refusal.Length == 0 ? (true, new { stored = true }, "stored grant " + definition.Id) : throw new ControlRoomRefusedException(refusal);
                    });

            case ControlRoomOperations.GrantsList:
                return new(string.Empty, string.Empty, async (reach, token) =>
                {
                    var grants = await store.List(controlRoom, token);
                    return (true, new ControlRoomGrantSet([.. grants.Select(_ => ControlRoomGrantMapping.ToState(ControlRoomGrantMapping.ToRecord(_), "environment"))]), "listed " + grants.Count + " grants");
                });

            case ControlRoomOperations.RevokeGrant:
                var revoke = ControlRoomJson.Read<ControlRoomRevokeGrantRequest>(request.Payload);
                return revoke is null || !ControlRoomSpecValidator.IsName(revoke.GrantId)
                    ? null
                    : new(revoke.GrantId, string.Empty, async (reach, token) =>
                        await store.Revoke(controlRoom, revoke.GrantId, revoke.WriteOnly, "plane", token)
                            ? (true, new { revoked = true }, "revoked grant " + revoke.GrantId)
                            : (false, new { }, string.Empty));

            case ControlRoomOperations.PodsList:
                var pods = ControlRoomJson.Read<PodsListRequest>(request.Payload) ?? new PodsListRequest(string.Empty);
                return pods.Namespace.Length > 0 && !ControlRoomSpecValidator.IsLabel(pods.Namespace)
                    ? null
                    : new(pods.Namespace, pods.Namespace, async (namespaces, token) =>
                    {
                        var size = ControlRoomBounds.PageSize(pods.PageSize);
                        var (items, more) = await cluster.ListPods(namespaces, size, token);
                        return (true, new ControlRoomPage<ControlRoomPod>(items, more), "listed " + items.Count + " pods");
                    });

            case ControlRoomOperations.PodsLogs:
                var logs = ControlRoomJson.Read<PodsLogsRequest>(request.Payload);
                return logs is null || !ControlRoomSpecValidator.IsLabel(logs.Namespace) || !ControlRoomSpecValidator.IsName(logs.Pod) || (logs.Container.Length > 0 && !ControlRoomSpecValidator.IsName(logs.Container))
                    ? null
                    : new(logs.Namespace + "/" + logs.Pod, logs.Namespace, async (reach, token) =>
                    {
                        var lines = Math.Clamp(logs.TailLines, 1, 2000);
                        var text = await cluster.ReadPodLog(logs.Namespace, logs.Pod, logs.Container, lines, token);
                        return text is null ? (false, new { }, string.Empty) : (true, ControlRoomTextAnswer.Of(text), $"read the log of {logs.Namespace}/{logs.Pod}");
                    });

            case ControlRoomOperations.K8sEvents:
                var events = ControlRoomJson.Read<K8sEventsRequest>(request.Payload);
                return events is null || !ControlRoomSpecValidator.IsLabel(events.Namespace)
                    ? null
                    : new(events.Namespace, events.Namespace, async (reach, token) =>
                    {
                        var (items, more) = await cluster.ListEvents(events.Namespace, ControlRoomBounds.PageSize(events.PageSize), token);
                        var redacted = 0;
                        var clean = new List<ControlRoomKubernetesEvent>();
                        foreach (var item in items)
                        {
                            var message = ControlRoomRedactor.Redact(item.Message);
                            redacted += message.Count;
                            clean.Add(item with { Message = message.Text });
                        }

                        return (true, new ControlRoomPage<ControlRoomKubernetesEvent>(clean, more, redacted), "listed " + clean.Count + " events");
                    });

            default:
                return null;
        }
    }
}
