// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A Kubernetes event, as <see cref="ControlRoomOperations.K8sEvents"/> reports it.
/// </summary>
/// <param name="Namespace">The namespace.</param>
/// <param name="Resource">What it is about, as <c>Kind/name</c>.</param>
/// <param name="Type">Normal or Warning.</param>
/// <param name="Reason">The reason.</param>
/// <param name="Message">The message, redacted.</param>
/// <param name="LastSeen">When it last happened.</param>
public record ControlRoomKubernetesEvent(string Namespace, string Resource, string Type, string Reason, string Message, DateTimeOffset? LastSeen);
