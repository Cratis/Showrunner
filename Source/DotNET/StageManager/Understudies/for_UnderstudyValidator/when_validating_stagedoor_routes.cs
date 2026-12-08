// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyValidator;

public class when_validating_stagedoor_routes : Specification
{
    static IEnumerable<string> Validate(params UnderstudyStagedoorRoute[] routes)
    {
        var spec = UnderstudySamples.Spec();
        spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example", Routes = [.. routes] } };
        return UnderstudyValidator.Validate(spec).Select(problem => problem.Reason);
    }

    static UnderstudyStagedoorRoute Route(string name, params string[] stores) => new() { Name = name, EnrollmentSecret = "code", EventStores = [.. stores] };

    [Fact] void should_accept_routes_that_own_different_stores() => Validate(Route("studio", "Studio"), Route("other", "Other")).ShouldBeEmpty();
    [Fact] void should_refuse_a_store_two_routes_own() => Validate(Route("a", "Studio"), Route("b", "Studio")).ShouldContain("StagedoorRouteOverlap");
    [Fact] void should_refuse_a_name_used_twice() => Validate(Route("a", "One"), Route("a", "Two")).ShouldContain("DuplicateStagedoorRoute");
    [Fact] void should_refuse_a_name_that_is_not_a_secret_name() => Validate(Route("Not Valid", "One")).ShouldContain("InvalidStagedoorRouteName");
    [Fact] void should_refuse_a_route_without_stores() => Validate(Route("a")).ShouldContain("StagedoorRouteIncomplete");
}
#endif
