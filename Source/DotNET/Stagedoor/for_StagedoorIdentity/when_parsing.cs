// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.Stagedoor.for_StagedoorIdentity;

public class when_parsing : Specification
{
    static readonly Guid _id = Guid.Parse("11111111-2222-3333-4444-555555555555");
    bool _parsed;
    StagedoorIdentity _identity;

    void Because() => _parsed = StagedoorIdentity.TryParse(new StagedoorIdentity("cratis.test", _id, "kernel").Format(), out _identity);

    [Fact] void should_read_what_it_wrote() => _parsed.ShouldBeTrue();
    [Fact] void should_keep_the_environment() => _identity.Environment.ShouldEqual(_id);
    [Fact] void should_keep_the_role() => _identity.Role.ShouldEqual("kernel");
    [Fact] void should_refuse_a_name_in_place_of_the_guid() => StagedoorIdentity.TryParse("spiffe://cratis.test/customer/fossekall/kernel/default", out _).ShouldBeFalse();
    [Fact] void should_refuse_a_path_that_climbs() => StagedoorIdentity.TryParse("spiffe://cratis.test/customer/" + _id + "/kernel/default/extra", out _).ShouldBeFalse();
    [Fact] void should_refuse_another_scheme() => StagedoorIdentity.TryParse("https://cratis.test/customer/" + _id + "/kernel/default", out _).ShouldBeFalse();
}
#endif
