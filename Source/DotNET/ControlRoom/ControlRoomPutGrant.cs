// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.PutGrant"/>: a grant for the environment to store, signed by the control plane.
/// </summary>
/// <param name="SignedGrant">The grant, signed with <see cref="ControlRoomGrants.SignDefinition"/>.</param>
public record ControlRoomPutGrant(string SignedGrant);
