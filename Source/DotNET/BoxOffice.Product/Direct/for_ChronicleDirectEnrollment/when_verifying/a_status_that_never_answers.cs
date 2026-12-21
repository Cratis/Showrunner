// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Federation;
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_verifying;

public class a_status_that_never_answers : a_chronicle_direct_enrollment
{
    DirectLinkHealth _result;

    async Task Because()
    {
        _enrollment = Enrollment(TimeSpan.Zero, TimeSpan.FromMilliseconds(100));
        _federation.GetStatus(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return default(FederationEnrollmentStatus)!;
        });
        _result = await _enrollment.Verify(CancellationToken.None);
    }

    [Fact] void should_be_unreachable_rather_than_wait_for_ever() => _result.ShouldEqual(DirectLinkHealth.Unreachable);
}
#endif
