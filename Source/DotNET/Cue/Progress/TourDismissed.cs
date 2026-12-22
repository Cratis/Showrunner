// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Progress;

/// <summary>
/// A person dismissed the offer to start a guided tour for the first time.
/// Appended under the person's <see cref="ViewerId"/>, with the person as compliance subject.
/// </summary>
/// <param name="Tour">The tour.</param>
[EventType]
public record TourDismissed(TourId Tour);
