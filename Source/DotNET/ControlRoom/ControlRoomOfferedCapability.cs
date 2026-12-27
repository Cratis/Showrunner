// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A capability an environment offers: in the catalogue, allowed by its policy and implemented by its operator.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Resource">The resource it works on.</param>
/// <param name="Access">Whether it reads or writes.</param>
/// <param name="Enforcement">What enforces it.</param>
/// <param name="Description">What it lets the holder do.</param>
/// <param name="Operation">The typed operation that carries it, or empty.</param>
/// <param name="RequestSchema">The JSON Schema of its request payload, as JSON, or empty when it takes none.</param>
/// <param name="AnswerSchema">The JSON Schema of its answer, as JSON, or empty when it is a stream.</param>
/// <param name="Policy">The policy that applies to it.</param>
public record ControlRoomOfferedCapability(
    string Name,
    string Resource,
    ControlRoomAccess Access,
    ControlRoomEnforcement Enforcement,
    string Description,
    string Operation,
    string RequestSchema,
    string AnswerSchema,
    ControlRoomPolicyRule Policy);
