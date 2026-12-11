// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.GuestList.Receiving;

/// <summary>
/// Records what the operator decided about audiences: turns a public event that arrived in the inbox into the matching
/// private fact and appends it to the stream of its level. A decision about a tenant or a user is recorded in the
/// namespace the tenant names; a decision about the system or a rehearsal is recorded where the operator published it, the
/// product's own namespace.
/// </summary>
/// <remarks>
/// <para>
/// Chronicle's forwarder delivers an event at least once, so the same event can arrive twice, and the inbox can be handed
/// the same event again after a failure. The private fact is appended with an idempotency key derived from the event
/// itself - the operator store, the product, the event type, when it occurred, its correlation id and its content - so every
/// copy of the same event yields one fact. The fact keeps the time the operator decided, so the newest decision wins
/// whatever order the decisions arrive in.
/// </para>
/// <para>
/// A decision for another product is ignored. A decision that names no audience, or no tenant, user, system or rehearsal its
/// level needs, is not recorded. A decision about a tenant the product does not have is not recorded either: a decision
/// never creates a tenant, so the operator repeats it once the tenant exists.
/// </para>
/// <para>
/// Nothing here is read from the operator at request time. What is recorded stays what it was while the connection to the
/// operator is down, and the inbox catches up when it is back.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client, to reach the event log of the namespace a decision is recorded in.</param>
/// <param name="options">GuestList's options, which name the product.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class GuestListInbox(IChronicleClient client, IOptions<GuestListOptions> options, ILogger<GuestListInbox> logger)
{
    /// <summary>
    /// Derives the idempotency key of an event from the operator store: the same for every copy of the event the forwarder
    /// delivers.
    /// </summary>
    /// <param name="operatorEvent">The public event the operator store sent.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="operatorStore">The operator store the event came from.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(object operatorEvent, EventContext context, EventStoreName operatorStore)
    {
        var identity = string.Join(
            '\n',
            operatorStore.Value,
            context.EventSourceId.Value,
            operatorEvent.GetType().FullName,
            context.Occurred.UtcTicks.ToString(CultureInfo.InvariantCulture),
            context.CorrelationId.Value.ToString("D"),
            JsonSerializer.Serialize(operatorEvent, operatorEvent.GetType()));
        return new($"guestlist-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}");
    }

    /// <summary>
    /// Receives an audience being granted.
    /// </summary>
    /// <param name="event">The public event.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="operatorStore">The operator store the event came from.</param>
    /// <returns>An awaitable task.</returns>
    public Task Receive(AudienceGranted @event, EventContext context, EventStoreName operatorStore) =>
        Record(@event, @event.Product, new(@event.Level, @event.TenantId, @event.UserId, @event.ClientId, @event.Rehearsal), @event.Audience.Value, new AudienceGrantRecorded(@event.Level, @event.Audience), context, operatorStore);

    /// <summary>
    /// Receives an audience being withdrawn.
    /// </summary>
    /// <param name="event">The public event.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="operatorStore">The operator store the event came from.</param>
    /// <returns>An awaitable task.</returns>
    public Task Receive(AudienceWithdrawn @event, EventContext context, EventStoreName operatorStore) =>
        Record(@event, @event.Product, new(@event.Level, @event.TenantId, @event.UserId, @event.ClientId, @event.Rehearsal), @event.Audience.Value, new AudienceWithdrawalRecorded(@event.Level, @event.Audience), context, operatorStore);

    /// <summary>
    /// Receives a part being suspended.
    /// </summary>
    /// <param name="event">The public event.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="operatorStore">The operator store the event came from.</param>
    /// <returns>An awaitable task.</returns>
    public Task Receive(PartSuspended @event, EventContext context, EventStoreName operatorStore) =>
        Record(@event, @event.Product, new(LevelOf(@event.Level), @event.TenantId, @event.UserId, SystemClientId.NotSet, @event.Rehearsal), @event.Part.Value, new PartSuspensionRecorded(@event.Level, @event.Part), context, operatorStore);

    /// <summary>
    /// Receives a part being resumed.
    /// </summary>
    /// <param name="event">The public event.</param>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="operatorStore">The operator store the event came from.</param>
    /// <returns>An awaitable task.</returns>
    public Task Receive(PartResumed @event, EventContext context, EventStoreName operatorStore) =>
        Record(@event, @event.Product, new(LevelOf(@event.Level), @event.TenantId, @event.UserId, SystemClientId.NotSet, @event.Rehearsal), @event.Part.Value, new PartResumeRecorded(@event.Level, @event.Part), context, operatorStore);

    /// <summary>
    /// Gets the level a suspension is recorded at: the same streams hold a level's audiences and its suspensions.
    /// </summary>
    /// <param name="level">The level of the suspension.</param>
    /// <returns>The level; one no level matches stays unmatched, and the decision is not recorded.</returns>
    static AudienceLevel LevelOf(SuspensionLevel level) => level switch
    {
        SuspensionLevel.Tenant => AudienceLevel.Tenant,
        SuspensionLevel.User => AudienceLevel.User,
        SuspensionLevel.System => AudienceLevel.System,
        SuspensionLevel.Rehearsal => AudienceLevel.Rehearsal,
        _ => (AudienceLevel)(-1)
    };

    async Task Record(
        object operatorEvent,
        Product product,
        Whom whom,
        string subject,
        object fact,
        EventContext context,
        EventStoreName operatorStore)
    {
        var level = whom.Level;
        var tenant = whom.Tenant?.Value ?? string.Empty;
        var eventType = operatorEvent.GetType().Name;
        if (product != options.Value.Product)
        {
            logger.ForAnotherProduct(eventType, operatorStore, product.Value);
            return;
        }

        if (string.IsNullOrWhiteSpace(subject) || !whom.IsNamed)
        {
            logger.Malformed(eventType, operatorStore, level);
            return;
        }

        var inbox = await client.GetEventStore(context.EventStore, context.Namespace);
        var @namespace = context.Namespace;
        if (level is not (AudienceLevel.System or AudienceLevel.NamedSystem or AudienceLevel.Rehearsal))
        {
            var found = (await inbox.GetNamespaces()).Where(name => string.Equals(name.Value, tenant, StringComparison.Ordinal)).Take(2).ToArray();
            if (found.Length != 1)
            {
                logger.UnknownTenant(eventType, operatorStore, tenant);
                return;
            }

            @namespace = found[0];
        }

        var store = await client.GetEventStore(context.EventStore, @namespace);
        var eventSourceId = GuestListStreams.For(level, whom.User ?? UserId.NotSet, whom.Client, whom.Rehearsal);
        var result = await store.EventLog.AppendOnce(
            eventSourceId,
            fact,
            KeyFor(operatorEvent, context, operatorStore),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (result.WasAlreadyAppended)
        {
            logger.AlreadyRecorded(fact.GetType().Name, eventSourceId, @namespace, operatorStore);
            return;
        }

        if (!result.IsSuccess)
        {
            throw new AudienceNotRecorded(fact.GetType(), eventSourceId, @namespace, operatorStore, result);
        }
    }

    /// <summary>
    /// Whom a decision is about: its level and what the level names. A public event published before a name was added to
    /// it reads that name as <see langword="null"/>, which is the same as empty.
    /// </summary>
    /// <param name="Level">The level.</param>
    /// <param name="Tenant">The tenant, for the tenant and user levels.</param>
    /// <param name="User">The user, for the user level.</param>
    /// <param name="Client">The client id, for the named system level.</param>
    /// <param name="Rehearsal">The rehearsal, for the rehearsal level.</param>
    sealed record Whom(AudienceLevel Level, TenantId? Tenant, UserId? User, SystemClientId? Client, RehearsalName? Rehearsal)
    {
        /// <summary>
        /// Gets whether the decision names what its level needs.
        /// </summary>
        public bool IsNamed => Level switch
        {
            AudienceLevel.Tenant => !string.IsNullOrWhiteSpace(Tenant?.Value),
            AudienceLevel.User => !string.IsNullOrWhiteSpace(Tenant?.Value) && !string.IsNullOrWhiteSpace(User?.Value),
            AudienceLevel.System => true,
            AudienceLevel.NamedSystem => !string.IsNullOrWhiteSpace(Client?.Value),
            AudienceLevel.Rehearsal => RehearsalName.IsValidName(Rehearsal?.Value),
            _ => false
        };
    }
}
