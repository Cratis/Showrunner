// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Claims;
using Cratis.Showrunner.Cue.given;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition.when_reporting_a_position;

/// <summary>
/// Without a signed-in person, the position cannot be recorded.
/// </summary>
public class a_viewer_who_is_not_signed_in : a_progressing_viewer<ReportTourPosition>
{
    protected override ClaimsPrincipal Principal => People.Anonymous;

    async Task Because() => _result = await _scenario.Execute(new ReportTourPosition(EventModeling, Chapter, 1));

    [Fact] void should_refuse_the_request() => _result.ShouldBeDenied();

    [Fact] async Task should_not_append_anything() => await _scenario.ShouldNotHaveAppendedEvents();
}
#endif
