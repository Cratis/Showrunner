// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Rendering;
using Cratis.Showrunner.Herald.Sending;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Acts on what the operator sent: validates each decision against the rules of the kind, queues the emails it asked for
/// through <see cref="IEmails"/>, tells the operator what it refused, and keeps <see cref="OperatorOverrides"/> in step with
/// what was recorded.
/// </summary>
/// <remarks>
/// <para>
/// The events arrive in an inbox of the product's own event store, which is where they stay recorded: the overrides are
/// rebuilt from there at start, so the product answers also when the operator is unreachable or has never connected. A decision
/// that was refused is refused again whenever it is read, with the same rules, and leaves the previous one in force.
/// </para>
/// <para>
/// A request is queued once whatever the number of deliveries: the email is recorded against an event source named after the
/// request, and a request whose source already has an email queued is not queued again.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="eventStores">The <see cref="HeraldEventStore"/> naming the application's event store.</param>
/// <param name="options">The <see cref="HeraldOptions"/>.</param>
/// <param name="templates">The <see cref="TemplateStore"/>, which holds the rules.</param>
/// <param name="renderer">The <see cref="EmailRenderer"/>, which checks a request can be rendered.</param>
/// <param name="emails">The <see cref="IEmails"/> a request is queued through.</param>
/// <param name="overrides">The <see cref="OperatorOverrides"/> to keep in step.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class OperatorInbox(
    IChronicleClient client,
    HeraldEventStore eventStores,
    IOptions<HeraldOptions> options,
    TemplateStore templates,
    EmailRenderer renderer,
    IEmails emails,
    OperatorOverrides overrides,
    ILogger<OperatorInbox> logger)
{
    static readonly Type[] _decisionTypes = [typeof(EmailTemplateDefined), typeof(EmailTemplateRemoved), typeof(EmailLookSet), typeof(EmailSenderSet), typeof(EmailServerSet)];

    /// <summary>
    /// Gets the public events the product receives from an operator.
    /// </summary>
    public static IReadOnlyList<Type> PublicEvents { get; } =
    [
        typeof(EmailTemplateDefined),
        typeof(EmailTemplateRemoved),
        typeof(EmailLookSet),
        typeof(EmailSenderSet),
        typeof(EmailServerSet),
        typeof(EmailRequested)
    ];

    /// <summary>
    /// Gets the inbox the events of an operator arrive in.
    /// </summary>
    /// <param name="operatorStore">The operator's event store.</param>
    /// <returns>The inbox.</returns>
    public static EventSequenceId SequenceFor(EventStoreName operatorStore) => new($"{EventSequenceId.InboxPrefix}{operatorStore.Value}");

    /// <summary>
    /// Gets the name of the event source an email the operator requested is recorded against.
    /// </summary>
    /// <param name="requestId">The request id.</param>
    /// <returns>The event source id.</returns>
    public static EventSourceId AboutRequest(string requestId) => new($"{HeraldOperatorOptions.RequestAboutPrefix}{requestId}");

    /// <summary>
    /// Gets the request an event source is about, when it is an email the operator requested.
    /// </summary>
    /// <param name="about">The event source id the email is recorded against.</param>
    /// <returns>The request id, or an empty string when the email is not one the operator requested.</returns>
    public static string RequestOf(EventSourceId about) =>
        about.Value.StartsWith(HeraldOperatorOptions.RequestAboutPrefix, StringComparison.Ordinal) ? about.Value[HeraldOperatorOptions.RequestAboutPrefix.Length..] : string.Empty;

    /// <summary>
    /// Handles one decision or request of the operator, and brings the overrides up to date.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Receive(object @event, EventContext context)
    {
        var settings = options.Value.Operator;
        if (!EnvironmentOf(@event).Equals(settings.Environment, StringComparison.Ordinal))
        {
            return;
        }

        if (@event is EmailRequested requested)
        {
            await Request(requested, context);
        }
        else
        {
            if (Check(@event) is { } refusal)
            {
                await Refuse(RequestIdOf(@event), SubjectOf(@event), KindOf(@event), refusal, context.EventStore, context.Namespace);
            }

            await Refresh(await StoreFor(context.EventStore, context.Namespace));
        }
    }

    /// <summary>
    /// Rebuilds what the operator decided from the events recorded in the inboxes, keeping only the decisions that follow the rules.
    /// </summary>
    /// <param name="eventStore">The event store the inboxes are in.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Refresh(IEventStore eventStore)
    {
        var settings = options.Value.Operator;
        var types = _decisionTypes.Select(eventStore.EventTypes.GetEventTypeFor).ToArray();
        List<AppendedEvent> recorded = [];
        foreach (var operatorStore in settings.OperatorStores)
        {
            recorded.AddRange(await eventStore.GetEventSequence(SequenceFor(operatorStore)).GetForEventSourceIdAndEventTypes(settings.Product, types));
        }

        Dictionary<(string Kind, string Language), TemplateOverride> defined = [];
        EmailLookOptions? look = null;
        EmailSenderOptions? sender = null;
        SmtpOptions? server = null;
        foreach (var appended in recorded.OrderBy(appended => appended.Context.Occurred).ThenBy(appended => appended.Context.SequenceNumber.Value))
        {
            var @event = appended.Content;
            if (!EnvironmentOf(@event).Equals(settings.Environment, StringComparison.Ordinal) || Check(@event) is not null)
            {
                continue;
            }

            switch (@event)
            {
                case EmailTemplateDefined template:
                    defined[(template.Kind, template.Language)] = new(template.Subject.Trim(), template.Preview.Trim(), template.Body);
                    break;
                case EmailTemplateRemoved removed:
                    defined.Remove((removed.Kind, removed.Language));
                    break;
                case EmailLookSet set:
                    look = new() { BrandColor = set.BrandColor, Footer = set.Footer };
                    break;
                case EmailSenderSet set:
                    sender = new() { Address = set.Address, Name = set.DisplayName, ReplyTo = set.ReplyTo };
                    break;
                case EmailServerSet set:
                    server = new() { Host = set.Host.Trim(), Port = set.Port, Security = Enum.Parse<SmtpSecurity>(set.Security, true), UserName = set.UserName, Password = set.Password };
                    break;
            }
        }

        overrides.Replace(new(defined, look, sender, server));
    }

    static string EnvironmentOf(object @event) => @event switch
    {
        EmailTemplateDefined defined => defined.Environment,
        EmailTemplateRemoved removed => removed.Environment,
        EmailLookSet look => look.Environment,
        EmailSenderSet sender => sender.Environment,
        EmailServerSet server => server.Environment,
        EmailRequested requested => requested.Environment,
        _ => string.Empty
    };

    static string RequestIdOf(object @event) => @event switch
    {
        EmailTemplateDefined defined => defined.RequestId,
        EmailLookSet look => look.RequestId,
        EmailSenderSet sender => sender.RequestId,
        EmailServerSet server => server.RequestId,
        EmailRequested requested => requested.RequestId,
        _ => string.Empty
    };

    static string SubjectOf(object @event) => @event switch
    {
        EmailTemplateDefined => "template",
        EmailLookSet => "look",
        EmailSenderSet => "sender",
        EmailServerSet => "server",
        _ => "request"
    };

    static string KindOf(object @event) => @event switch
    {
        EmailTemplateDefined defined => defined.Kind,
        EmailRequested requested => requested.Kind,
        _ => string.Empty
    };

    static bool IsColor(string value) => value is ['#', .. var digits] && digits.Length == 6 && digits.All(char.IsAsciiHexDigit);

    async Task Request(EmailRequested requested, EventContext context)
    {
        var settings = options.Value.Operator;
        var store = await StoreFor(context.EventStore, context.Namespace);
        if (!settings.RequestableKinds.Contains(requested.Kind, StringComparer.Ordinal))
        {
            await Refuse(requested.RequestId, "request", requested.Kind, $"The product does not let an operator request the '{requested.Kind}' email.", context.EventStore, context.Namespace);
            return;
        }

        var values = requested.Values.ToDictionary(pair => pair.Key, pair => pair.Value);
        var language = requested.Language.Length == 0 ? null : (EmailLanguage?)requested.Language;
        try
        {
            if (!MailboxAddress.TryParse(requested.Recipient, out var mailbox) || mailbox is not { Address.Length: > 0 })
            {
                throw new EmailCannotBeRendered("The address the email is for is not an email address.");
            }

            renderer.Render(requested.Kind, language, values);
        }
        catch (EmailCannotBeRendered exception)
        {
            await Refuse(requested.RequestId, "request", requested.Kind, exception.Message, context.EventStore, context.Namespace);
            return;
        }

        var about = AboutRequest(requested.RequestId);
        var herald = await HeraldStoreFor();
        var queued = herald.EventTypes.GetEventTypeFor(typeof(EmailQueued));
        var existing = await herald.EventLog.GetForEventSourceIdAndEventTypes(about, [queued]);
        if (existing.Count > 0)
        {
            logger.AlreadyQueued(requested.RequestId);
            return;
        }

        await emails.Send(
            new EmailRequest(requested.Kind, about, requested.Recipient, values)
            {
                ToName = requested.RecipientName,
                Language = language,
                Subject = context.Subject
            });
        logger.Queued(requested.RequestId);
    }

    string? Check(object @event)
    {
        try
        {
            switch (@event)
            {
                case EmailTemplateDefined defined:
                    templates.Validate(defined.Kind, defined.Language, defined.Subject, defined.Preview, defined.Body);
                    break;
                case EmailLookSet look when !IsColor(look.BrandColor):
                    return "The brand color must be a color like #2563eb.";
                case EmailSenderSet sender when !MailboxAddress.TryParse(sender.Address, out _):
                    return "The sender address is not an email address.";
                case EmailSenderSet sender when sender.ReplyTo.Length > 0 && !MailboxAddress.TryParse(sender.ReplyTo, out _):
                    return "The reply-to address is not an email address.";
                case EmailServerSet server when server.Host.Trim().Length == 0:
                    return "The mail server needs a host.";
                case EmailServerSet server when server.Port is < 1 or > 65535:
                    return "The mail server's port must be between 1 and 65535.";
                case EmailServerSet server when !Enum.TryParse<SmtpSecurity>(server.Security, true, out _):
                    return "The mail server's security must be None, StartTls or Tls.";
            }
        }
        catch (EmailCannotBeRendered exception)
        {
            return exception.Message;
        }

        return null;
    }

    async Task Refuse(string requestId, string subject, string kind, string reason, EventStoreName eventStore, EventStoreNamespaceName @namespace)
    {
        var settings = options.Value.Operator;
        logger.Refused(subject, requestId, reason);
        if (!settings.Reports)
        {
            return;
        }

        var store = await StoreFor(eventStore, @namespace);
        using var audience = EventTags.Audience(settings.OperatorAudience!);
        var result = await store.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            settings.Product,
            new EmailRefused(requestId, subject, kind, reason),
            new IdempotencyKey($"herald-refused-{requestId}-{subject}"));
        if (!result.IsSuccess && !result.WasAlreadyAppended && !result.HasIdempotencyConflicts)
        {
            throw new InvalidOperationException($"The event store refused to record that '{requestId}' was refused.");
        }
    }

    async Task<IEventStore> StoreFor(EventStoreName eventStore, EventStoreNamespaceName @namespace) => await client.GetEventStore(eventStore, @namespace);

    async Task<IEventStore> HeraldStoreFor() => await client.GetEventStore(eventStores.Name, options.Value.Namespace);
}
