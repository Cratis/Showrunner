// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Schema;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Works out what an environment offers, for the <c>describe</c> operation: the capabilities in the catalogue that its policy allows and its operator can serve,
/// with the JSON Schema of each, and what a holder can reach. A consumer builds its tools and grant dialogs from this and nothing else.
/// </summary>
/// <param name="cluster">The <see cref="IControlRoomCluster"/>.</param>
/// <param name="toolRunner">The <see cref="IControlRoomToolRunner"/>.</param>
public class ControlRoomDescriber(IControlRoomCluster cluster, IControlRoomToolRunner toolRunner)
{
    /// <summary>
    /// The capabilities this operator serves without a tool pod, each with the types of its request and its answer.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, (Type? Request, Type? Answer)> Typed = new Dictionary<string, (Type?, Type?)>(StringComparer.Ordinal)
    {
        ["env.status"] = (null, typeof(ControlRoomStatusAnswer)),
        ["env.metrics"] = (typeof(MetricsRequest), typeof(ControlRoomMetricsAnswer)),
        ["k8s.restart"] = (typeof(RestartDeploymentRequest), null),
        ["k8s.scale"] = (typeof(ScaleDeploymentRequest), null),
        ["pods.delete"] = (typeof(DeleteEvictedPodsRequest), null),
        ["remedy.run"] = (typeof(RunJobRequest), null),
        ["pods.list"] = (typeof(PodsListRequest), typeof(ControlRoomPage<ControlRoomPod>)),
        ["pods.logs"] = (typeof(PodsLogsRequest), typeof(ControlRoomTextAnswer)),
        ["k8s.events"] = (typeof(K8sEventsRequest), typeof(ControlRoomPage<ControlRoomKubernetesEvent>)),
        ["grants.list"] = (null, typeof(ControlRoomGrantSet)),
        ["grants.revoke"] = (typeof(ControlRoomRevokeGrantRequest), null)
    };

    /// <summary>
    /// Describes an environment.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="version">The version of the operator.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomDescription"/>.</returns>
    public async Task<ControlRoomDescription> Describe(ControlRoom controlRoom, string version, CancellationToken cancellationToken)
    {
        var spec = controlRoom.Spec;
        var offered = new List<ControlRoomOfferedCapability>();
        foreach (var capability in ControlRoomCapabilities.All)
        {
            var served = Typed.TryGetValue(capability.Name, out var types)
                || (toolRunner.Available && capability.Enforcement is ControlRoomEnforcement.ToolPod or ControlRoomEnforcement.Stream);
            var rule = served ? ControlRoomPolicy.RuleFor(spec, capability.Name) : null;
            if (rule is null)
            {
                continue;
            }

            offered.Add(new(
                capability.Name,
                capability.Resource,
                capability.Access,
                capability.Enforcement,
                capability.Description,
                capability.Operation.Length > 0 ? capability.Operation : capability.Name,
                Schema(types.Request),
                Schema(types.Answer),
                rule));
        }

        var namespaces = ControlRoomNames.Namespaces(controlRoom);
        var productions = await cluster.ListProductions(namespaces, cancellationToken);
        return new(
            ControlRoomContract.Revision,
            version,
            [.. offered.Where(_ => _.Access == ControlRoomAccess.Read)],
            [.. offered.Where(_ => _.Access == ControlRoomAccess.Write)],
            new(namespaces, productions, [], []),
            spec.MaximumActiveGrants,
            spec.AgentSessions);
    }

    static string Schema(Type? type) =>
        type is null ? string.Empty : ControlRoomJson.Options.GetJsonSchemaAsNode(type).ToJsonString();
}
