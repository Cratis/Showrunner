// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnectionCalls.given;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnectionCalls.when_receiving;

public class the_page_when_the_deployment_sets_the_addresses : a_direct_page
{
    Answer _answer;

    async Task Because()
    {
        _options.Direct.LinkEndpoint = "https://link.example.com";
        _options.Direct.TunnelEndpoint = "https://tunnel.example.com";
        _answer = await Open();
    }

    [Fact] void should_still_ask_for_the_code() => _answer.Html.ShouldContain("name=\"code\"");
    [Fact] void should_not_ask_for_the_link() => _answer.Html.ShouldNotContain("name=\"endpoint\"");
    [Fact] void should_not_ask_for_the_tunnel() => _answer.Html.ShouldNotContain("name=\"tunnel\"");
}
#endif
