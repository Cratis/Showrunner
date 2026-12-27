// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What the control plane signs to let an environment run one request. The signature binds it to that request, and the environment must also refuse a second delivery of the same request id, which is what makes it good for one run: for whom, what, on what, until when. The environment checks the signature,
/// the operation, the target and the expiry before it acts, so a request that arrives on the tunnel without one does nothing.
/// </summary>
/// <param name="Subject">The person or agent the operation is run for.</param>
/// <param name="RequestId">The id of the request the grant is for. A grant is good for that request only, and for one delivery of it.</param>
/// <param name="Operation">The operation, one of <see cref="ControlRoomOperations"/>.</param>
/// <param name="Target">What the operation is run on, such as <c>namespace/name</c>, or empty when it has no target.</param>
/// <param name="ExpiresAt">When the grant stops being good.</param>
/// <param name="Audience">The identity of the environment the request is for, as its certificate carries it. An environment refuses a grant made for another. Absent in a grant from a control plane that does not say.</param>
/// <param name="PayloadDigest">The SHA-256 of the request's payload, in lowercase hex, so that what is run is what was granted. Absent in a grant from a control plane that does not say.</param>
/// <param name="GrantId">The id of the stored <see cref="ControlRoomGrantDefinition"/> the request runs under. Absent for a request that stands alone, which only the operations its control room resource allows can be.</param>
/// <param name="Actor">The agent or harness that made the request. Subject is the person it is made for.</param>
/// <param name="Session">The id of the session the request belongs to.</param>
public record ControlRoomGrant(string Subject, string RequestId, string Operation, string Target, DateTimeOffset ExpiresAt, string? Audience = null, string? PayloadDigest = null, string? GrantId = null, string? Actor = null, string? Session = null);
