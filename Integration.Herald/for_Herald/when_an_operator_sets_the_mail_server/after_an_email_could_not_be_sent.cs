// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Integration.given;
using Cratis.Showrunner.Herald.Sending;

namespace Cratis.Showrunner.Herald.Integration.for_Herald.when_an_operator_sets_the_mail_server;

/// <summary>
/// A product with no mail server of its own cannot send an email. Its operator then publishes a mail server, with a password, as an
/// event addressed to the product: the product keeps it, and the email that waited goes out through it.
/// </summary>
[Collection(ChronicleCollection.Name)]
public class after_an_email_could_not_be_sent : Specification
{
    const string Password = "operator-given-password";
    static readonly EventSourceId _invitation = "invitation-3";

    AnInvitationTemplate _files;
    CapturingSmtpServer _server;
    AnOperator _operator;
    HeraldApplication _application;
    EmailId _id;
    EmailAttemptFailed _failedAttempt;
    EmailSent _sent;
    SmtpOptions _kept;

    async Task Because()
    {
        _files = new();
        _server = new();
        _server.Start();
        _operator = await AnOperator.Start(ChronicleInfrastructure.Current);
        _application = await HeraldApplication.Start(ChronicleInfrastructure.Current, _files.Templates, _files.Images, _server.Port, _operator.StoreName);

        _id = await _application.Emails.Send(new EmailRequest(
            "invitation",
            _invitation,
            "grace@example.com",
            new Dictionary<string, string> { ["invitation.link"] = "https://ledger.example.com/join", ["inviter.name"] = "Ada" }));
        _failedAttempt = await _application.WaitFor<EmailAttemptFailed>(_invitation, _id);

        await _operator.Publish("ledger", new EmailServerSet("production", "127.0.0.1", _server.Port, "None", string.Empty, Password, "request-1"));
        _sent = await _application.WaitFor<EmailSent>(_invitation, _id);
        _kept = _application.Overrides.Server!;
    }

    async Task Destroy()
    {
        await _application.DisposeAsync();
        await _operator.DisposeAsync();
        await _server.DisposeAsync();
        _files.Dispose();
    }

    [Fact] void should_have_failed_first_for_want_of_a_server() => Assert.Contains("No mail server is set", _failedAttempt.Reason.Value);
    [Fact] void should_send_it_through_the_server_the_operator_set() => Assert.Single(_server.Received);
    [Fact] void should_keep_the_server() => Assert.Equal($"127.0.0.1:{_server.Port} (None)", _kept.ToString());
    [Fact] void should_keep_the_password_the_operator_gave() => Assert.Equal(Password, _kept.Password);
    [Fact] void should_not_put_the_password_in_the_facts_about_the_email() => Assert.DoesNotContain(Password, _failedAttempt.Reason.Value);
}
