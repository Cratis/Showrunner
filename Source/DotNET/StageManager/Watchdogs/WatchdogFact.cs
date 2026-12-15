// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// A fact the operator is about to publish.
/// </summary>
/// <param name="IdempotencyKey">Names the fact, so appending it twice (a crash between appending and remembering) is appending it once.</param>
/// <param name="Payload">The event.</param>
public record WatchdogFact(string IdempotencyKey, object Payload);
