// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Herald.Operator;
using Cratis.Showrunner.Herald.Transport;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.for_SmtpEmailTransport.when_sending;

public class without_a_mail_server : Specification
{
    EmailTransportException? _exception;

    async Task Because()
    {
        var transport = new SmtpEmailTransport(Options.Create(new HeraldOptions()), new OperatorOverrides());
        try
        {
            await transport.Send(new EmailMessage(new EmailAddress("from@example.test", "From"), new EmailAddress("to@example.test", "To"), null, "Subject", "Text", "<p>Html</p>", []));
        }
        catch (EmailTransportException exception)
        {
            _exception = exception;
        }
    }

    [Fact] void should_fail_so_it_is_tried_again_once_a_server_is_set() => _exception!.Permanent.ShouldBeFalse();
    [Fact] void should_say_no_server_is_set() => _exception!.Message.ShouldContain("No mail server is set");
}
#endif
