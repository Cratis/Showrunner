// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle;
using Cratis.Showrunner.Herald.Contracts.Emails;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Ante.for_InvitationEmails.when_handling;

/// <summary>
/// A token is sent as an email once with its key, a token with no address sends nothing, and a rejection reaches the application.
/// </summary>
public class a_token_and_a_rejection : Specification
{
    IEmails _emails;
    IInvitationRejections _rejections;
    InvitationEmails _reactor;
    EventContext _context;
    EmailRequest? _sent;

    void Establish()
    {
        _emails = Substitute.For<IEmails>();
        _emails.Send(Arg.Do<EmailRequest>(request => _sent = request), Arg.Any<CancellationToken>()).Returns(callInfo => Task.FromResult(EmailId.New()));
        _rejections = Substitute.For<IInvitationRejections>();
        _context = EventContext.Empty with { EventSourceId = "invitation-9" };
        _reactor = new InvitationEmails(_emails, _rejections, Options.Create(new HeraldAnteOptions { PublicBaseAddress = "https://app.example.com" }));
    }

    async Task Because()
    {
        await _reactor.TokenIssued(new InvitationTokenIssued(InvitationFlowType.JoinTenant, "tok", DateTimeOffset.UnixEpoch), _context);
        await _reactor.TokenIssued(new InvitationTokenIssued(InvitationFlowType.JoinTenant, "tok", DateTimeOffset.UnixEpoch) { Email = new Email("grace@example.com") }, _context);
        await _reactor.Rejected(new InvitationRejected(InvitationRejectionReason.InvalidRecipient), _context);
    }

    [Fact] void should_send_one_email() => _emails.Received(1).Send(Arg.Any<EmailRequest>(), Arg.Any<CancellationToken>());

    [Fact] void should_send_it_with_the_key_of_the_token() => _sent!.IdempotencyKey.ShouldEqual(InvitationEmail.KeyFor(new EventSourceId("invitation-9"), "tok"));

    [Fact] void should_pass_the_rejection_on() => _rejections.Received(1).Rejected(new EventSourceId("invitation-9"), InvitationRejectionReason.InvalidRecipient, _context);
}
#endif
