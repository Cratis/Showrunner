// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_verifying;

public class an_enrollment_that_has_not_connected_when_looked_at_once : a_chronicle_direct_enrollment
{
    DirectLinkHealth _result;

    async Task Because()
    {
        _enrollment = Enrollment(TimeSpan.FromSeconds(30));
        _federation.GetStatus(Arg.Any<CancellationToken>()).Returns(Enrolled(connected: false, exchanged: false));
        _result = await _enrollment.VerifyAtOnce(CancellationToken.None);
    }

    [Fact] void should_say_it_is_not_connected_without_waiting() => _result.ShouldEqual(DirectLinkHealth.Unreachable);
    [Fact] void should_read_the_status_once() => _federation.Received(1).GetStatus(Arg.Any<CancellationToken>());
}
#endif
