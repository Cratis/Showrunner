// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Ante.for_InvitationEmail.when_building;

/// <summary>
/// The key is the same for the same token, different for a reissued token and for another invitation, and never holds the token.
/// </summary>
public class the_same_token_and_a_reissued_one : Specification
{
    string _first;
    string _again;
    string _reissued;
    string _other;

    void Because()
    {
        _first = InvitationEmail.KeyFor(new EventSourceId("invitation-1"), "token-a");
        _again = InvitationEmail.KeyFor(new EventSourceId("invitation-1"), "token-a");
        _reissued = InvitationEmail.KeyFor(new EventSourceId("invitation-1"), "token-b");
        _other = InvitationEmail.KeyFor(new EventSourceId("invitation-2"), "token-a");
    }

    [Fact] void should_be_the_same_for_the_same_token() => _first.ShouldEqual(_again);

    [Fact] void should_differ_for_a_reissued_token() => _reissued.ShouldNotEqual(_first);

    [Fact] void should_differ_for_another_invitation() => _other.ShouldNotEqual(_first);

    [Fact] void should_not_hold_the_token() => _first.ShouldNotContain("token-a");
}
#endif
