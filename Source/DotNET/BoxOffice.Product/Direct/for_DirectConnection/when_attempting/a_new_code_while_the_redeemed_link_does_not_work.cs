// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_new_code_while_the_redeemed_link_does_not_work : a_direct_connection
{
    DirectAttemptResult _first;
    DirectAttemptResult _second;

    async Task Because()
    {
        Redeems();
        Connects(DirectLinkHealth.Unreachable);
        _first = await _connection.Attempt(Code, null, CancellationToken.None);

        Connects(DirectLinkHealth.Healthy);
        _second = await _connection.Attempt(Code, null, CancellationToken.None);
    }

    [Fact] void should_have_failed_the_first_time() => _first.ShouldEqual(DirectAttemptResult.ConnectionFailed);
    [Fact] void should_connect_with_the_new_code() => _second.ShouldEqual(DirectAttemptResult.Connected);
    [Fact] void should_redeem_the_new_code_instead_of_keeping_the_old_link() => _enrollment.Received(2).Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>());
}
#endif
