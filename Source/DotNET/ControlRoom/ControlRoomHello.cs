// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What an environment says about itself when it opens the tunnel.
/// </summary>
/// <param name="Version">The version of the operator that opened the tunnel.</param>
/// <param name="Namespace">The namespace of the control room resource in the environment.</param>
/// <param name="Operations">The operations the environment allows, a subset of <see cref="ControlRoomOperations"/>.</param>
/// <param name="Revision">The <see cref="ControlRoomContract"/> revision the operator speaks. A hello without one is revision 1.</param>
public record ControlRoomHello(string Version, string Namespace, IReadOnlyList<string> Operations, int Revision = ControlRoomContract.First);
