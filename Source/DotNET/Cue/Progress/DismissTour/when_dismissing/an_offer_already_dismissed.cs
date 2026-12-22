// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.DismissTour.when_dismissing;

/// <summary>
/// Dismissing an offer twice records only the first dismissal.
/// </summary>
public class an_offer_already_dismissed : a_progressing_viewer<DismissTour>
{
    void Establish() => Given(new TourDismissed(EventModeling));

    async Task Because() => _result = await _scenario.Execute(new DismissTour(EventModeling));

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact] async Task should_not_append_anything() => await _scenario.ShouldNotHaveAppendedEvents();
}
#endif
