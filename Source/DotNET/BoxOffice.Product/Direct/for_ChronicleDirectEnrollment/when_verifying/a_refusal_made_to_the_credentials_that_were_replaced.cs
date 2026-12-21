// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_verifying;

public class a_refusal_made_to_the_credentials_that_were_replaced : a_chronicle_direct_enrollment
{
    DirectLinkHealth _result;

    async Task Because()
    {
        _enrollment = Enrollment(TimeSpan.FromSeconds(30));
        Status(Enrolled(connected: false, denied: true), Enrolled());
        _result = await _enrollment.Verify(CancellationToken.None, afterRedeeming: true);
    }

    [Fact] void should_wait_for_the_new_credentials_to_connect() => _result.ShouldEqual(DirectLinkHealth.Healthy);
}
#endif
