// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.PodsList"/>.
/// </summary>
/// <param name="Namespace">The namespace, or empty for every namespace the control room may read.</param>
/// <param name="PageSize">The size of a page, bounded by <see cref="ControlRoomBounds.MaximumPageSize"/>.</param>
public record PodsListRequest(string Namespace, int PageSize = 0);

/// <summary>
/// A pod, as <see cref="ControlRoomOperations.PodsList"/> reports it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Name">The name.</param>
/// <param name="Phase">The phase.</param>
/// <param name="Restarts">The restarts of its containers.</param>
/// <param name="Node">The node it runs on.</param>
public record ControlRoomPod(string Namespace, string Name, string Phase, int Restarts, string Node);

/// <summary>
/// The payload of <see cref="ControlRoomOperations.PodsLogs"/>.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Pod">The pod.</param>
/// <param name="Container">The container, or empty for its only one.</param>
/// <param name="TailLines">How many of the last lines, bounded by <see cref="ControlRoomBounds"/>.</param>
public record PodsLogsRequest(string Namespace, string Pod, string Container = "", int TailLines = 200);

/// <summary>
/// The payload of <see cref="ControlRoomOperations.K8sEvents"/>.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="PageSize">The size of a page.</param>
public record K8sEventsRequest(string Namespace, int PageSize = 0);

/// <summary>
/// A Kubernetes event, as <see cref="ControlRoomOperations.K8sEvents"/> reports it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Object">What it is about, as <c>Kind/name</c>.</param>
/// <param name="Type">Normal or Warning.</param>
/// <param name="Reason">The reason.</param>
/// <param name="Message">The message, redacted.</param>
/// <param name="LastSeen">When it last happened.</param>
public record ControlRoomKubernetesEvent(string Namespace, string Object, string Type, string Reason, string Message, DateTimeOffset? LastSeen);
