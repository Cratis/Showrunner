// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Federation;
using Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_ChronicleDirectEnrollment.when_verifying;

public class a_caller_that_gives_up : a_chronicle_direct_enrollment
{
    Exception _error;

    async Task Because()
    {
        using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        _federation.GetStatus(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return default(FederationEnrollmentStatus)!;
        });
        _error = await Catch.Exception(() => _enrollment.Verify(cancelled.Token));
    }

    [Fact] void should_let_the_cancellation_through() => (_error is OperationCanceledException).ShouldBeTrue();
}
#endif
