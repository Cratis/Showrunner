// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The limits a grant puts on one capability, beyond its name and target. Each is enforced in the environment and recorded in the audit.
/// </summary>
/// <param name="Operations">For <c>mongo.write</c>: the operations allowed, such as <c>update</c> and <c>insert</c>. <c>delete</c> is allowed only when it is named. Empty allows update and insert.</param>
/// <param name="Collections">For <c>mongo.write</c>: the collections that may be written, as <c>database.collection</c>. Empty allows the granted databases.</param>
/// <param name="MaximumDocuments">For <c>mongo.write</c>: the most documents one request may affect. Zero means the environment's own limit.</param>
/// <param name="MaximumConcurrent">The most requests of this grant that run at once. Zero means the environment's own limit.</param>
/// <param name="BytesPerSecond">The bandwidth of the streams of this grant. Zero means the environment's own limit.</param>
/// <param name="IncludePersonalData">Whether fields that Chronicle marks as personal data are left unmasked in answers.</param>
public record ControlRoomGrantLimits(
    IReadOnlyList<string>? Operations = null,
    IReadOnlyList<string>? Collections = null,
    int MaximumDocuments = 0,
    int MaximumConcurrent = 0,
    long BytesPerSecond = 0,
    bool IncludePersonalData = false);
