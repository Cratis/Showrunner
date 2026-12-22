// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress.FinishTour;

/// <summary>
/// The signed-in person and what <see cref="FinishTour"/> knows before it decides.
/// </summary>
/// <param name="Viewer">The signed-in person.</param>
/// <param name="Started">Whether they had started the tour.</param>
/// <param name="AlreadyFinished">Whether they had finished the tour.</param>
public record TourFinish(ViewerSubject Viewer, bool Started, bool AlreadyFinished);
