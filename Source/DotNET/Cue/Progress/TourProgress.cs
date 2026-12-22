// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// What a person has done with one guided tour.
/// </summary>
/// <param name="Tour">The tour.</param>
/// <param name="Started">Whether they started it.</param>
/// <param name="Finished">Whether they finished it.</param>
/// <param name="Dismissed">Whether they dismissed the offer to start it.</param>
/// <param name="Position">Where they stopped, if recorded.</param>
public record TourProgress(TourId Tour, bool Started, bool Finished, bool Dismissed, TourPosition? Position);
