// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition;

/// <summary>
/// The signed-in person and what <see cref="ReportTourPosition"/> knows before it decides.
/// </summary>
/// <param name="Viewer">The signed-in person.</param>
/// <param name="Started">Whether they had started the tour.</param>
/// <param name="Current">Their previously recorded position, if any.</param>
public record TourPositionReport(ViewerSubject Viewer, bool Started, TourPosition? Current);
