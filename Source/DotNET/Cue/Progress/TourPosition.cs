// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// Where a person stopped in a guided tour.
/// </summary>
/// <param name="Chapter">The chapter.</param>
/// <param name="Line">The zero-based line within the chapter.</param>
public record TourPosition(ChapterId Chapter, int Line);
