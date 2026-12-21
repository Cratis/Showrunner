// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress.DismissTour;

/// <summary>
/// The signed-in person and what <see cref="DismissTour"/> knows before it decides.
/// </summary>
/// <param name="Viewer">The signed-in person.</param>
/// <param name="AlreadyDismissed">Whether they had dismissed the offer.</param>
public record TourDismissal(ViewerSubject Viewer, bool AlreadyDismissed);
