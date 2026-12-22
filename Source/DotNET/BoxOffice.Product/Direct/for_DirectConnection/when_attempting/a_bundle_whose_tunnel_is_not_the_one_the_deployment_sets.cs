// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_bundle_whose_tunnel_is_not_the_one_the_deployment_sets : a_direct_connection
{
    DirectAttemptResult _result;

    async Task Because()
    {
        _options.Direct.TunnelEndpoint = "https://tunnel.example.com";
        Redeems();
        var bundle = new ControlRoomEnrollmentBundle("kernel-code", "control-room-code", "https://elsewhere.example.net").Format();
        _result = await _connection.Attempt(bundle, null, CancellationToken.None);
    }

    [Fact] void should_refuse_it() => _result.ShouldEqual(DirectAttemptResult.EndpointRefused);
    [Fact] void should_spend_no_code() => _enrollment.DidNotReceive().Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>());
}
#endif
