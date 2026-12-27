// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// One page of a list answer.
/// </summary>
/// <typeparam name="T">The type of an item.</typeparam>
/// <param name="Items">The items of this page.</param>
/// <param name="Truncated">Whether there are more than this page holds.</param>
/// <param name="Redacted">How many values were masked in the items.</param>
/// <param name="Continue">The token to ask for the next page with, or empty on the last page.</param>
public record ControlRoomPage<T>(IReadOnlyList<T> Items, bool Truncated, int Redacted = 0, string Continue = "") : IControlRoomBoundedAnswer;
