// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Codes;

namespace Cratis.Showrunner.Stagedoor.for_EnrollmentBundle;

public class when_reading_what_a_person_pastes : Specification
{
    static readonly EnrollmentCode _kernel = new("https://link.cratis.test", "AB12", Guid.NewGuid(), "secret-1", "kernel");
    static readonly EnrollmentCode _manager = new("https://link.cratis.test", "AB12", Guid.NewGuid(), "secret-2", "stage-manager");
    EnrollmentBundle _bundle;

    void Because() => EnrollmentBundle.TryParse(new EnrollmentBundle([_kernel, _manager]).Format(), out _bundle);

    [Fact] void should_keep_every_part() => _bundle.Codes.Select(code => code.Role).ShouldContainOnly("kernel", "stage-manager");
    [Fact] void should_keep_the_secret_of_each_part() => _bundle.Codes.Single(code => code.Role == "kernel").Secret.ShouldEqual("secret-1");
    [Fact] void should_read_a_single_code_as_a_bundle_of_one() => (EnrollmentBundle.TryParse(_kernel.Format(), out var one) && one.Codes.Count == 1).ShouldBeTrue();
    [Fact] void should_refuse_a_role_twice() => EnrollmentBundle.TryParse(new EnrollmentBundle([_kernel, _kernel]).Format(), out _).ShouldBeFalse();
    [Fact] void should_refuse_text_that_is_not_a_code() => EnrollmentBundle.TryParse("cfe1.not-ours", out _).ShouldBeFalse();
}
#endif
