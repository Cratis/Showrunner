// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What the control plane signs to let an environment run one request: for whom, what, on what, until when. The environment checks the signature,
/// the operation, the target and the expiry before it acts, so a request that arrives on the tunnel without one does nothing.
/// </summary>
/// <param name="Subject">The person or agent the operation is run for.</param>
/// <param name="RequestId">The id of the request the grant is for. A grant is good for that request only.</param>
/// <param name="Operation">The operation, one of <see cref="ControlRoomOperations"/>.</param>
/// <param name="Target">What the operation is run on, such as <c>namespace/name</c>, or empty when it has no target.</param>
/// <param name="ExpiresAt">When the grant stops being good.</param>
public record ControlRoomGrant(string Subject, string RequestId, string Operation, string Target, DateTimeOffset ExpiresAt);
