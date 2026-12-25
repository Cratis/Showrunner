// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Ante.for_InvitationEmail.when_building;

/// <summary>
/// A token from before the publication carried the address has nobody to send to.
/// </summary>
public class a_token_without_an_address : Specification
{
    EmailRequest? _request;

    void Because() => _request = InvitationEmail.For(
        new InvitationTokenIssued(InvitationFlowType.JoinTenant, "tok", DateTimeOffset.UnixEpoch),
        new EventSourceId("invitation-3"),
        new HeraldAnteOptions { PublicBaseAddress = "https://app.example.com" });

    [Fact] void should_send_nothing() => _request.ShouldBeNull();
}
#endif
