// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Deletes the evicted pods of one namespace.
/// </summary>
/// <param name="Namespace">The namespace.</param>
public record DeleteEvictedPodsRequest(string Namespace);
