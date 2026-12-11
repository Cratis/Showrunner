// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// Defines which rehearsals the application declares, with their presets, so the product can report them to the operator
/// with the rest of its declaration. The application declares its rehearsals to Arc; GuestList only reports what it is told.
/// </summary>
public interface IDeclaredRehearsals
{
    /// <summary>
    /// Gets the rehearsals the application declares now.
    /// </summary>
    IReadOnlyCollection<RehearsalDeclaration> Current { get; }
}
