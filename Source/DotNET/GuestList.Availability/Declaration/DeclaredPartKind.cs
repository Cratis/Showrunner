// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// What kind of part of the application a product reports.
/// </summary>
public enum DeclaredPartKind
{
    /// <summary>
    /// A module.
    /// </summary>
    Module = 0,

    /// <summary>
    /// A feature.
    /// </summary>
    Feature = 1,

    /// <summary>
    /// A slice.
    /// </summary>
    Slice = 2,

    /// <summary>
    /// A command.
    /// </summary>
    Command = 3,

    /// <summary>
    /// A query.
    /// </summary>
    Query = 4,

    /// <summary>
    /// A screen.
    /// </summary>
    Screen = 5
}
