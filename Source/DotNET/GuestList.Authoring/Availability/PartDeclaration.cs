// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// A part of a product an operator can suspend.
/// </summary>
/// <param name="Kind">What kind of part it is: <c>Module</c>, <c>Feature</c>, <c>Slice</c>, <c>Command</c>, <c>Query</c> or <c>Screen</c>.</param>
/// <param name="Path">The path that suspends it, see <see cref="PartSuspended"/>.</param>
/// <param name="Name">The name to show.</param>
public record PartDeclaration(string Kind, PartPath Path, string Name);
