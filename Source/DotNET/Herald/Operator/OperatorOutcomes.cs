// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Publishes what became of an email to the operator: sent, failed or bounced, each as the public event the operator reads.
/// </summary>
/// <remarks>
/// <para>
/// An email that came from, or concerns, the operator ends in exactly one published outcome: the facts are published once, each
/// with an idempotency key made from the email and the outcome, so a delivery that is repeated finds it already published. A
/// product's own mail stays private unless <see cref="HeraldOperatorOptions.PublishAllOutcomes"/> says otherwise.
/// </para>
/// <para>
/// None of the published events carries the recipient, a value or a credential: they name the email, its kind, its language, the
/// attempts and the request.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client, to reach the outbox of the store the fact was recorded in.</param>
/// <param name="options">The <see cref="HeraldOptions"/>.</param>
[Singleton]
public class OperatorOutcomes(IChronicleClient client, IOptions<HeraldOptions> options)
{
    readonly Lock _lock = new();
    bool _observed;

    /// <summary>
    /// Gets the identity of the reactor that publishes the outcomes.
    /// </summary>
    public static ReactorId Id { get; } = new("Cratis.Showrunner.Herald.Operator.OperatorOutcomes");

    /// <summary>
    /// Observes the event log for the facts of delivery, unless it already does.
    /// </summary>
    /// <param name="eventStore">The event store Herald records in.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Observe(IEventStore eventStore)
    {
        lock (_lock)
        {
            if (_observed)
            {
                return;
            }
        }

        await eventStore.Reactors.Register(Id, reactor => reactor
            .OnEventSequence(EventSequenceId.Log)
            .NotReplayable()
            .On<EmailSent>((@event, context) => Publish(
                context,
                @event.EmailId.Value,
                nameof(EmailSent),
                request => new EmailDeliveryReportedSent(@event.EmailId.Value, @event.Kind.Value, @event.Language.Value, @event.Attempts, request)))
            .On<EmailFailed>((@event, context) => Publish(
                context,
                @event.EmailId.Value,
                nameof(EmailFailed),
                request => new EmailDeliveryReportedFailed(@event.EmailId.Value, @event.Kind.Value, @event.Language.Value, @event.Attempts, @event.Reason.Value, request)))
            .On<EmailBounced>((@event, context) => Publish(
                context,
                @event.EmailId.Value,
                nameof(EmailBounced),
                request => new EmailDeliveryReportedBounced(@event.EmailId.Value, @event.Kind.Value, @event.Reason.Value, request))));

        lock (_lock)
        {
            _observed = true;
        }
    }

    async Task Publish(EventContext context, Guid emailId, string outcome, Func<string, object> outcomeFor)
    {
        var settings = options.Value.Operator;
        var request = OperatorInbox.RequestOf(context.EventSourceId);
        if (!settings.Reports || (request.Length == 0 && !settings.PublishAllOutcomes))
        {
            return;
        }

        var eventStore = await client.GetEventStore(context.EventStore, context.Namespace);
        using var audience = EventTags.Audience(settings.OperatorAudience!);
        var result = await eventStore.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            settings.Product,
            outcomeFor(request),
            new IdempotencyKey($"herald-outcome-{outcome}-{emailId:N}"),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);
        if (!result.IsSuccess && !result.WasAlreadyAppended && !result.HasIdempotencyConflicts)
        {
            throw new InvalidOperationException($"The event store refused to publish that email {emailId} was {outcome}.");
        }
    }
}
