// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// A person reached a line in a guided tour. The latest position is where they can continue.
/// Appended under the person's <see cref="ViewerId"/>, with the person as compliance subject.
/// </summary>
/// <param name="Tour">The tour.</param>
/// <param name="Chapter">The chapter.</param>
/// <param name="Line">The zero-based line within the chapter.</param>
[EventType]
public record TourPositionReached(TourId Tour, ChapterId Chapter, int Line);
