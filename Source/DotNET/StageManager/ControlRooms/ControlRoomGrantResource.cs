// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What a holder, such as an agent session, is allowed to do in this environment. The environment owns it: whoever runs the environment can list it with
/// <c>kubectl get controlroomgrants</c> and take it away with <c>kubectl delete</c>, and it takes effect at once.
/// </summary>
[KubernetesEntity(Group = StageManagerApi.Group, ApiVersion = StageManagerApi.Version, Kind = "ControlRoomGrant", PluralName = "controlroomgrants")]
public partial class ControlRoomGrantResource : CustomKubernetesEntity<ControlRoomGrantSpec, ControlRoomGrantStatus>;
