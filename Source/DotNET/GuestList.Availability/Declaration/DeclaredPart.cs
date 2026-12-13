// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// A part of the application, as a product reports it so an operator can pick it to suspend.
/// </summary>
/// <param name="Kind">What kind of part it is.</param>
/// <param name="Path">The path that suspends it.</param>
/// <param name="Name">The name to show.</param>
public record DeclaredPart(DeclaredPartKind Kind, PartPath Path, string Name);
