// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Ante.for_InvitationEmail.when_building;

/// <summary>
/// An invitation to create an organization is the email of the create kind, and gives only the values it has.
/// </summary>
public class a_create_invitation_with_only_what_is_required : Specification
{
    EmailRequest? _request;

    void Because() => _request = InvitationEmail.For(
        new InvitationTokenIssued(InvitationFlowType.CreateTenant, "tok", DateTimeOffset.UnixEpoch) { Email = new Email("grace@example.com") },
        new EventSourceId("invitation-2"),
        new HeraldAnteOptions { PublicBaseAddress = "https://app.example.com", CreateKind = "welcome-founder" });

    [Fact] void should_use_the_configured_create_kind() => _request!.Kind.Value.ShouldEqual("welcome-founder");

    [Fact] void should_give_only_the_link() => _request!.Values.Keys.ShouldContainOnly("invitation.link");

    [Fact] void should_use_the_default_language() => _request!.Language.ShouldBeNull();

    [Fact] void should_not_name_the_invitee() => _request!.ToName.ShouldBeEmpty();
}
#endif
