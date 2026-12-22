// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG

namespace Cratis.Showrunner.ControlRoom.Plane.Environments.for_ControlRoomEnvironmentIds;

public class when_checking_a_name : Specification
{
    [Theory]
    [InlineData("fossekall")]
    [InlineData("a")]
    [InlineData("prod-eu-1")]
    public void should_accept_a_lowercase_label(string name) => ControlRoomEnvironmentIds.IsValid(name).ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("Upper")]
    [InlineData("with.dot")]
    [InlineData("with space")]
    [InlineData("a/b")]
    public void should_refuse_anything_else(string name) => ControlRoomEnvironmentIds.IsValid(name).ShouldBeFalse();

    [Fact] void should_refuse_a_name_longer_than_a_label() => ControlRoomEnvironmentIds.IsValid(new string('a', 64)).ShouldBeFalse();
    [Fact] void should_find_the_environment_in_an_enrollment_id() => ControlRoomEnvironmentIds.EnvironmentOf(ControlRoomEnvironmentIds.NewEnrollmentId("fossekall")).ShouldEqual("fossekall");
    [Fact] void should_not_find_an_environment_in_an_id_that_is_not_ours() => ControlRoomEnvironmentIds.EnvironmentOf("../etc.passwd").ShouldBeNull();
}
#endif
