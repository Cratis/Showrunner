// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// An operation that was read from a request and is ready to run.
/// </summary>
/// <param name="Target">What it acts on, which the grant must cover, as <c>namespace/name</c>, or empty.</param>
/// <param name="Namespace">The namespace it acts in, or empty when it has none.</param>
/// <param name="Run">Runs it, with the namespaces it may reach.</param>
internal sealed record PlannedOperation(string Target, string Namespace, Func<IEnumerable<string>, CancellationToken, Task<(bool Succeeded, object Answer, string Outcome)>> Run);
