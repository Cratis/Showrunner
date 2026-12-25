// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Ante.for_InvitationEmail.when_building;

/// <summary>
/// An invitation to join an organization becomes the email of the join kind with everything the template needs from the token.
/// </summary>
public class a_join_invitation : Specification
{
    EmailRequest? _request;

    void Because() => _request = InvitationEmail.For(
        new InvitationTokenIssued(InvitationFlowType.JoinTenant, "the.token", new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero))
        {
            Email = new Email("grace@example.com"),
            TenantName = new TenantName("Acme"),
            InviteeName = new InviteeName("Grace"),
            InviterName = new InviterName("Ada"),
            Message = new InvitationMessage("Welcome aboard"),
            Language = "nb-NO"
        },
        new EventSourceId("invitation-1"),
        new HeraldAnteOptions { PublicBaseAddress = "https://app.example.com/" });

    [Fact] void should_use_the_join_kind() => _request!.Kind.Value.ShouldEqual("invitation-to-join");

    [Fact] void should_be_about_the_invitation() => _request!.About.Value.ShouldEqual("invitation-1");

    [Fact] void should_be_to_the_invitee() => _request!.To.ShouldEqual("grace@example.com");

    [Fact] void should_name_the_invitee() => _request!.ToName.ShouldEqual("Grace");

    [Fact] void should_link_to_the_token_on_the_public_address() => _request!.Values["invitation.link"].ShouldEqual("https://app.example.com/invite/the.token");

    [Fact] void should_give_the_organization() => _request!.Values["organization.name"].ShouldEqual("Acme");

    [Fact] void should_give_the_inviter() => _request!.Values["inviter.name"].ShouldEqual("Ada");

    [Fact] void should_give_the_message() => _request!.Values["invitation.message"].ShouldEqual("Welcome aboard");

    [Fact] void should_give_when_the_link_expires() => _request!.Values["invitation.expires"].ShouldEqual("2030-01-02T03:04:05.0000000+00:00");

    [Fact] void should_write_it_in_the_language_of_the_request() => _request!.Language!.Value.ShouldEqual("nb-NO");
}
#endif
