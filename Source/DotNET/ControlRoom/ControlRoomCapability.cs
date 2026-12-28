// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// One named thing an environment can be allowed to do, and what it is enforced by.
/// </summary>
/// <param name="Name">The name, such as <c>pods.logs</c> or <c>chronicle.write</c>. A grant names capabilities, or globs of them such as <c>chronicle.*</c>.</param>
/// <param name="Resource">The kind of resource it works on, such as <c>Pods</c> or <c>MongoDB</c>.</param>
/// <param name="Access">Whether it reads or writes.</param>
/// <param name="Enforcement">What enforces it in the environment.</param>
/// <param name="Description">What it lets the holder do.</param>
/// <param name="Operation">The typed operation of <see cref="ControlRoomOperations"/> that carries it, or empty when it is only reached through a tool pod or a stream.</param>
public record ControlRoomCapability(string Name, string Resource, ControlRoomAccess Access, ControlRoomEnforcement Enforcement, string Description, string Operation = "");
