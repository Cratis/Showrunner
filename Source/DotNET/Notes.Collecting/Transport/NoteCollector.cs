// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Notes.Collecting.Access;
using Cratis.Showrunner.Notes.Collecting.Receiving;
using Cratis.Showrunner.Notes.Collecting.Responding.AcknowledgeNote;
using Cratis.Showrunner.Notes.Collecting.Responding.AddressNote;
using Cratis.Showrunner.Notes.Collecting.Responding.DeclineNote;
using Cratis.Showrunner.Notes.Collecting.Tenancy;
using Cratis.Showrunner.Notes.Contracts.Transport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Notes.Collecting.Transport;

/// <summary>
/// The collector's side of the HTTP transport: stores the notes an application relays, says how far it stored them and
/// hands the application the answers.
/// </summary>
/// <remarks>
/// <para>
/// The publication the caller authenticated as decides the namespace. The tenant a posted note names is never used to pick
/// one: it is compared with the publication's tenant, and a batch with a note that names another is rejected whole and
/// logged without its content.
/// </para>
/// <para>
/// The publication a note names is not trusted either. A note that names another than the caller authenticated as is
/// skipped, and so is anything that would change a note recorded from another publication: a withdrawal, a staged marker
/// or a second note under its id. A staged marker without a recorded note is skipped too. The rest of the batch is stored
/// and the position moves past what was skipped, so an application that was given a new publication id can still relay
/// what it recorded under the new one. The caller is answered as if everything was stored; how many were skipped is only
/// logged, once per batch.
/// </para>
/// <para>
/// A note is translated by <see cref="PrivateEvents.For"/> and recorded by <see cref="AppEventTranslator.Record"/>, the
/// same code the same-kernel transport uses, so both record the same private facts. It is recorded once per publication,
/// source and outbox sequence number: the idempotency key is made of the three. A batch is read and checked in full before
/// any note of it is recorded, and its position is recorded last, so a batch that fails halfway is sent again and the
/// notes it did record are found.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client, to reach the namespace of the tenant.</param>
/// <param name="options">The Chronicle client options, which name the collecting event store when nothing else does.</param>
/// <param name="translator">Records a fact of an application.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class NoteCollector(IChronicleClient client, IOptions<ChronicleClientOptions> options, AppEventTranslator translator, ILogger<NoteCollector> logger)
{
    /// <summary>
    /// The most answers handed out in one call.
    /// </summary>
    public const int ResponsePageSize = 100;

    static readonly Dictionary<string, Type> _applicationEvents = PrivateEvents.FromApplications
        .ToDictionary(type => type.GetEventType().Id.Value);

    static readonly Type[] _operatorFacts = [typeof(OperatorAcknowledgedNote), typeof(OperatorAddressedNote), typeof(OperatorDeclinedNote)];

    /// <summary>
    /// Initializes a new instance of the <see cref="NoteCollector"/> class.
    /// </summary>
    /// <param name="client">The Chronicle client, to reach the namespace of the tenant.</param>
    /// <param name="options">The Chronicle client options.</param>
    /// <param name="translator">Records a fact of an application.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="eventStore">The <see cref="NotesEventStore"/> naming the collecting event store.</param>
    public NoteCollector(
        IChronicleClient client,
        IOptions<ChronicleClientOptions> options,
        AppEventTranslator translator,
        ILogger<NoteCollector> logger,
        NotesEventStore eventStore)
        : this(client, options, translator, logger) => EventStore = eventStore;

    NotesEventStore EventStore { get => field ??= NotesEventStore.ForClientOptions(options); init; }

    /// <summary>
    /// Derives the idempotency key of a relayed note.
    /// </summary>
    /// <param name="publicationId">The publication.</param>
    /// <param name="source">The event log of the application the note was relayed from.</param>
    /// <param name="sequenceNumber">The sequence number of the note in the outbox of the application.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(PublicationId publicationId, string source, ulong sequenceNumber) =>
        new($"notes-collecting-http-{publicationId.Value}-{source}-{sequenceNumber}");

    /// <summary>
    /// Stores the notes an application relayed.
    /// </summary>
    /// <param name="publicationId">The publication the caller authenticated as.</param>
    /// <param name="publication">What is known about the publication.</param>
    /// <param name="source">The event log of the application the notes were relayed from; empty for the default.</param>
    /// <param name="notes">The notes, in outbox order.</param>
    /// <returns>How the batch was received.</returns>
    public async Task<CollectOutcome> Collect(PublicationId publicationId, NotesPublication publication, string source, IReadOnlyList<PublishedNoteEvent> notes)
    {
        var translated = new List<(PublishedNoteEvent Note, EventSourceId NoteId, string EventType, object Fact)>();
        var skipped = 0;
        foreach (var note in notes.OrderBy(_ => _.SequenceNumber))
        {
            if (!_applicationEvents.TryGetValue(note.EventType.Id, out var type) || note.EventType.Generation != type.GetEventType().Generation.Value)
            {
                logger.NotAnApplicationEvent(publicationId, note.SequenceNumber, note.EventType.Id);
                continue;
            }

            if (Read(note, type) is not { } content || !Guid.TryParse(note.EventSourceId, out var id) || PrivateEvents.For(content, publication.AppStore) is not { } fact)
            {
                logger.Unreadable(publicationId, note.SequenceNumber);
                return CollectOutcome.Invalid;
            }

            if (!string.Equals(fact.TenantId.Value, publication.TenantId.Value, StringComparison.Ordinal))
            {
                logger.TenantMismatch(publicationId, note.SequenceNumber);
                return CollectOutcome.TenantMismatch;
            }

            if (SentBy(fact.Fact).Application is { } named && named.PublicationId != publicationId)
            {
                skipped++;
                continue;
            }

            // The id is kept in one spelling, so a note cannot be reached again as another by writing its id differently.
            translated.Add((note, id.ToString(), type.Name, fact.Fact));
        }

        if (await Tenant(publication) is not var (tenant, @namespace))
        {
            logger.UnknownTenant(publicationId);
            return CollectOutcome.UnknownTenant;
        }

        var appStore = new EventStoreName(publication.AppStore.Value);

        // A relayed note arrives without its tags, so the collector names the application by its store: the answers are
        // addressed to it (they travel back over HTTP, so nothing filters on this audience, but every answer needs one).
        using var from = EventTags.Scope(Cratis.Showrunner.Notes.Contracts.AudienceTags.From, appStore.Value);
        var stored = 0;
        foreach (var (note, noteId, eventType, fact) in translated)
        {
            var opener = await Opener(tenant, noteId);
            if (opener is null ? fact is NoteOnStagedApplicationReceived : !IsFrom(opener, publicationId, publication))
            {
                skipped++;
                continue;
            }

            await translator.Record(
                tenant,
                @namespace,
                publication.TenantId,
                fact,
                noteId,
                KeyFor(publicationId, source, note.SequenceNumber),
                note.CorrelationId is { } correlation ? new(correlation) : Cratis.Execution.CorrelationId.New(),
                note.Occurred,
                string.IsNullOrEmpty(note.Subject) ? Subject.NotSet : new(note.Subject),
                appStore,
                eventType);
            stored++;
        }

        if (skipped > 0)
        {
            logger.SkippedForAnotherPublication(publicationId, skipped);
        }

        if (notes.Count > 0)
        {
            var highest = notes.Max(_ => _.SequenceNumber);
            await Advance(tenant, publicationId, source, highest);
            logger.Stored(publicationId, stored, highest);
        }

        return CollectOutcome.Stored;
    }

    /// <summary>
    /// Gets the highest outbox sequence number stored for a publication and source.
    /// </summary>
    /// <param name="publicationId">The publication.</param>
    /// <param name="publication">What is known about the publication.</param>
    /// <param name="source">The event log of the application; empty for the default.</param>
    /// <returns>The sequence number, or <see langword="null"/> when none was stored; a <see cref="CollectOutcome"/> other than stored when the tenant has no namespace.</returns>
    public async Task<(CollectOutcome Outcome, ulong? Position)> Position(PublicationId publicationId, NotesPublication publication, string source)
    {
        if (await Tenant(publication) is not var (tenant, _))
        {
            logger.UnknownTenant(publicationId);
            return (CollectOutcome.UnknownTenant, null);
        }

        var recorded = await tenant.EventLog.GetForEventSourceIdAndEventTypes(PositionOf(publicationId, source), [tenant.EventTypes.GetEventTypeFor(typeof(NoteSequenceCollected))]);
        var positions = recorded.Select(_ => ((NoteSequenceCollected)_.Content).SequenceNumber).ToArray();
        return (CollectOutcome.Stored, positions.Length == 0 ? null : positions.Max());
    }

    /// <summary>
    /// Gets what the builder did with the notes of a publication, after a cursor.
    /// </summary>
    /// <param name="publicationId">The publication.</param>
    /// <param name="publication">What is known about the publication.</param>
    /// <param name="after">The cursor of the last answer the caller saw; zero for all.</param>
    /// <returns>The answers in cursor order, at most <see cref="ResponsePageSize"/>; a <see cref="CollectOutcome"/> other than stored when the tenant has no namespace.</returns>
    public async Task<(CollectOutcome Outcome, IReadOnlyList<NoteResponse> Responses)> Responses(PublicationId publicationId, NotesPublication publication, ulong after)
    {
        if (await Tenant(publication) is not var (tenant, _))
        {
            logger.UnknownTenant(publicationId);
            return (CollectOutcome.UnknownTenant, []);
        }

        var types = _operatorFacts.Select(tenant.EventTypes.GetEventTypeFor).ToArray();

        // A cursor is the sequence number of the answer plus one, so the answers after a cursor start at that sequence number.
        var answers = await tenant.EventLog.GetFromSequenceNumber(new EventSequenceNumber(after), filterEventTypes: types);
        var belongs = new Dictionary<string, bool>();
        var responses = new List<NoteResponse>();
        foreach (var answer in answers.OrderBy(_ => _.Context.SequenceNumber.Value))
        {
            if (responses.Count == ResponsePageSize)
            {
                break;
            }

            var noteId = answer.Context.EventSourceId.Value;
            if (!belongs.TryGetValue(noteId, out var ours))
            {
                ours = await BelongsTo(tenant, answer.Context.EventSourceId, publicationId);
                belongs[noteId] = ours;
            }

            if (ours && Guid.TryParse(noteId, out var guid))
            {
                responses.Add(Describe(answer, guid));
            }
        }

        return (CollectOutcome.Stored, responses);
    }

    /// <summary>
    /// Gets the users the desk lets give feedback in the publication's tenant, from the decisions recorded in its namespace.
    /// </summary>
    /// <param name="publicationId">The publication.</param>
    /// <param name="publication">What is known about the publication.</param>
    /// <param name="knownVersion">The version of the list the caller already has, <see langword="null"/> when it has none.</param>
    /// <returns>
    /// The list, or <see langword="null"/> in its place when <paramref name="knownVersion"/> is still current; a
    /// <see cref="CollectOutcome"/> other than stored when the tenant has no namespace.
    /// </returns>
    /// <remarks>
    /// The list is derived from the decisions themselves and never from a projection, so it cannot be behind what was
    /// recorded. The version is one more than the highest sequence number of the decisions in the tenant's namespace, found
    /// without reading them, so a caller that already has the current list costs one lookup. The latest decision for a user
    /// by the time the desk made it stands, and at the same time the revocation wins, the rule the application applies when
    /// the desk's decisions reach it through the kernel.
    /// </remarks>
    public async Task<(CollectOutcome Outcome, FeedbackAccessGrants? Grants)> Access(PublicationId publicationId, NotesPublication publication, ulong? knownVersion)
    {
        if (await Tenant(publication) is not var (tenant, _))
        {
            logger.UnknownTenant(publicationId);
            return (CollectOutcome.UnknownTenant, null);
        }

        var types = AccessPrivateEvents.Facts.Select(tenant.EventTypes.GetEventTypeFor).ToArray();
        var tail = await tenant.EventLog.GetTailSequenceNumber(filterEventTypes: types);
        var version = tail.IsActualValue ? tail.Value + 1 : 0UL;
        if (knownVersion == version)
        {
            return (CollectOutcome.Stored, null);
        }

        var decisions = await tenant.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: types);

        // A decision recorded since the tail was read is in the list, so the version says so.
        version = Math.Max(version, decisions.Count == 0 ? 0UL : decisions.Max(decision => decision.Context.SequenceNumber.Value) + 1);

        var latest = new Dictionary<string, (DateTimeOffset Occurred, bool Granted)>();
        foreach (var decision in decisions.OrderBy(_ => _.Context.SequenceNumber.Value))
        {
            var granted = decision.Content is FeedbackAccessGrantReceived;
            var giver = decision.Context.EventSourceId.Value;
            var occurred = decision.Context.Occurred;
            if (!latest.TryGetValue(giver, out var current)
                || occurred > current.Occurred
                || (occurred == current.Occurred && !granted))
            {
                latest[giver] = (occurred, granted);
            }
        }

        var givers = latest
            .Where(entry => entry.Value.Granted)
            .Select(entry => Guid.TryParse(entry.Key, out var giver) ? giver : Guid.Empty)
            .Where(giver => giver != Guid.Empty)
            .Order()
            .ToArray();
        return (CollectOutcome.Stored, new FeedbackAccessGrants(version, givers));
    }

    static EventSourceId PositionOf(PublicationId publicationId, string source) => new($"{publicationId.Value}|{source}");

    static object? Read(PublishedNoteEvent note, Type type)
    {
        try
        {
            return note.Content.Deserialize(type, NotesTransportJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static NoteResponse Describe(AppendedEvent answer, Guid noteId)
    {
        var cursor = answer.Context.SequenceNumber.Value + 1;
        return answer.Content switch
        {
            OperatorAddressedNote addressed => new(cursor, noteId, NoteResponseKind.Addressed, answer.Context.Occurred, addressed.Version.Value),
            OperatorDeclinedNote declined => new(cursor, noteId, NoteResponseKind.Declined, answer.Context.Occurred, null, declined.Reason.Value),
            _ => new(cursor, noteId, NoteResponseKind.Acknowledged, answer.Context.Occurred)
        };
    }

    static async Task<bool> BelongsTo(IEventStore tenant, EventSourceId noteId, PublicationId publicationId) =>
        await Opener(tenant, noteId) is { } opener && SentBy(opener).Application?.PublicationId == publicationId;

    static bool IsFrom(object opener, PublicationId publicationId, NotesPublication publication)
    {
        // A note that does not name its application is known only by the store it was recorded from.
        var (appStore, application) = SentBy(opener);
        return application is null ? appStore == publication.AppStore : application.PublicationId == publicationId;
    }

    static async Task<object?> Opener(IEventStore tenant, EventSourceId noteId)
    {
        Type[] received =
        [
            typeof(NoteOnContextReceived),
            typeof(NoteOnSlicesReceived),
            typeof(NoteOnScreenReceived),
            typeof(NoteOnComponentReceived),
            typeof(ComponentPropertyChangeReceived)
        ];
        var openers = received.Select(tenant.EventTypes.GetEventTypeFor).ToArray();
        var opened = await tenant.EventLog.GetForEventSourceIdAndEventTypes(noteId, openers);
        return opened.Count > 0 ? opened[0].Content : null;
    }

    static (AppStoreName? AppStore, PublishedApplication? Application) SentBy(object received) => received switch
    {
        NoteOnContextReceived note => (note.AppStore, note.Application),
        NoteOnSlicesReceived note => (note.AppStore, note.Application),
        NoteOnScreenReceived note => (note.AppStore, note.Application),
        NoteOnComponentReceived note => (note.AppStore, note.Application),
        ComponentPropertyChangeReceived note => (note.AppStore, note.Application),
        _ => (null, null)
    };

    async Task Advance(IEventStore tenant, PublicationId publicationId, string source, ulong highest)
    {
        var eventSourceId = PositionOf(publicationId, source);
        var recorded = await tenant.EventLog.GetForEventSourceIdAndEventTypes(eventSourceId, [tenant.EventTypes.GetEventTypeFor(typeof(NoteSequenceCollected))]);
        if (recorded.Any(_ => ((NoteSequenceCollected)_.Content).SequenceNumber >= highest))
        {
            return;
        }

        var result = await tenant.EventLog.AppendOnce(
            eventSourceId,
            new NoteSequenceCollected(publicationId, source, highest),
            new($"notes-collecting-position-{publicationId.Value}-{source}-{highest}"));
        if (!result.IsSuccess && !result.WasAlreadyAppended)
        {
            throw new NoteFactNotRecorded(typeof(NoteSequenceCollected), eventSourceId, tenant.Namespace, result);
        }
    }

    async Task<(IEventStore Store, EventStoreNamespaceName Namespace)?> Tenant(NotesPublication publication)
    {
        var name = EventStore.Name;
        var root = await client.GetEventStore(name, EventStoreNamespaceName.Default);
        var found = TenantNamespaces.Find(await root.GetNamespaces(), publication.TenantId);
        if (found.Namespace is not { } @namespace)
        {
            return null;
        }

        return (await client.GetEventStore(name, @namespace), @namespace);
    }
}
