// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Rehearsals;

/// <summary>
/// Defines which rehearsals the application declares, with their presets and who they are there for, so the product can
/// report them to the operator with the rest of its declaration. The application declares its rehearsals to Arc; GuestList
/// only reports what it is told.
/// </summary>
public interface IDeclaredRehearsals
{
    /// <summary>
    /// Gets the rehearsals the application declares now.
    /// </summary>
    IReadOnlyCollection<RehearsalDeclaration> Current { get; }

    /// <summary>
    /// Gets who the rehearsals the application declares are there for: the audiences that make each one available for
    /// selection and for overriding availability inside it. A rehearsal that is not listed declares neither. None by default.
    /// </summary>
    IReadOnlyCollection<RehearsalAccessDeclaration> Access => [];
}
