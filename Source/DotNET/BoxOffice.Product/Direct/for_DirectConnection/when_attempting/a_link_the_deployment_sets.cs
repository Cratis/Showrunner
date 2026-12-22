// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.when_attempting;

public class a_link_the_deployment_sets : a_direct_connection
{
    async Task Because()
    {
        _options.Direct.LinkEndpoint = "https://chronicle.example.com";
        Redeems();
        Connects(DirectLinkHealth.Healthy);
        await _connection.Attempt(Code, "https://typed.example.net", CancellationToken.None);
    }

    [Fact] void should_pin_the_host_the_code_must_carry() => _enrollment.Received(1).Redeem(Arg.Is<DirectEnrollmentRequest>(request => request.ExpectedHost == "chronicle.example.com"), Arg.Any<CancellationToken>());
    [Fact] void should_ignore_what_was_typed() => _enrollment.Received(1).Redeem(Arg.Is<DirectEnrollmentRequest>(request => request.Endpoint == null), Arg.Any<CancellationToken>());
}
#endif
