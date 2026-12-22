// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.Auditing;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;

namespace Cratis.Showrunner.Cue;

/// <summary>
/// Appends the facts that record a person's tour progress directly, since Arc cannot enroll keyed events.
/// </summary>
internal static class TourEventAppender
{
    /// <summary>
    /// Appends the events in one batch, with a key on each milestone so that only the first append records it.
    /// </summary>
    /// <param name="eventLog">The log to append to.</param>
    /// <param name="command">The executing command context.</param>
    /// <param name="viewer">The person the events are about.</param>
    /// <param name="tour">The tour the events are about.</param>
    /// <param name="events">The events, in order.</param>
    /// <returns>A task that completes when the events are recorded, or were already.</returns>
    /// <exception cref="InvalidOperationException">Chronicle refused the events.</exception>
    internal static async Task Append(IEventLog eventLog, CommandContext command, ViewerSubject viewer, TourId tour, params object[] events)
    {
        var viewerId = ViewerId.For(viewer);
        EventSourceId source = viewerId;
        var subject = new Subject(viewerId.Value);

        // Chronicle takes the identity from the current command flow. Add the sequence-specific
        // causation that Arc also attaches per returned event, using its public, PII-aware command properties.
        var properties = CommandCausation.PropertiesFor(command.Type, command.Command);
        properties[CommandCausation.EventSequenceIdProperty] = eventLog.Id;
        var causation = new Causation(DateTimeOffset.Now, CommandCausation.Type, properties);
        var batch = events.Select(@event => new EventForEventSourceId(source, @event, causation)
        {
            Subject = subject,
            IdempotencyKey = @event is TourStarted or TourFinished or TourDismissed
                ? KeyFor(viewerId, tour, @event.GetType().GetEventType().Id)
                : null
        });

        // The key settles races. An application concurrency strategy must not impose a competing tail check.
        var result = await eventLog.AppendMany(batch, correlationId: command.CorrelationId, concurrencyScopes: new Dictionary<EventSourceId, ConcurrencyScope>
        {
            [source] = ConcurrencyScope.None
        });

        // Arc observes failed immediate appends on the transaction owner. Also fail here so a nested command
        // reports its own failure and a conflict cannot pass through AppendManyResult.IsSuccess by itself.
        if (!result.IsSuccess || result.HasIdempotencyConflicts)
        {
            var reasons = string.Join(", ", FailureReasons(result).Distinct());
            throw new InvalidOperationException($"Chronicle refused to record the tour progress: {reasons}.");
        }
    }

    static IEnumerable<string> FailureReasons(AppendManyResult result)
    {
        foreach (var conflict in result.IdempotencyConflicts)
        {
            yield return $"{nameof(IdempotencyKeyConflict)}={conflict.Reason}";
        }
        foreach (var violation in result.ConstraintViolations)
        {
            yield return $"{nameof(ConstraintViolation)}={violation.ConstraintType}";
        }
        if (result.HasConcurrencyViolations)
        {
            yield return nameof(ConcurrencyViolation);
        }
        foreach (var error in result.Errors)
        {
            yield return $"{nameof(AppendError)}={SafeErrorCode(error.Value)}";
        }
    }

    /// <summary>
    /// Gets the code of an error, or Unknown for anything else, because an <see cref="AppendError"/> can also carry free
    /// text from Chronicle that must not end up in an exception.
    /// </summary>
    /// <param name="value">The value of the error.</param>
    /// <returns>The code.</returns>
    static string SafeErrorCode(string value) => value switch
    {
        nameof(AppendError.AppendOutcomeUnknown) or
        nameof(AppendError.SchedulesDelivering) or
        nameof(AppendError.SchedulesRefused) or
        nameof(AppendError.SchedulesNotSupported) or
        nameof(AppendError.SequenceNumberCollisionsPersisted) or
        nameof(AppendError.CompensatedEventNotFound) or
        nameof(AppendError.EventTypeDoesNotCompensateEventType) => value,
        _ => nameof(AppendError.Unknown)
    };

    static IdempotencyKey KeyFor(ViewerId viewerId, TourId tour, EventTypeId eventType)
    {
        // Permanent once released: lowercase SHA-256 of the three UTF-8 fields in this order, each prefixed
        // with its four-byte big-endian byte length. Changing this would stop deduplication against stored keys.
        using var input = new MemoryStream();
        WriteField(input, viewerId.Value);
        WriteField(input, tour.Value);
        WriteField(input, eventType.Value);
        return new(Convert.ToHexStringLower(SHA256.HashData(input.GetBuffer().AsSpan(0, (int)input.Length))));
    }

    static void WriteField(Stream stream, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        stream.Write(length);
        stream.Write(bytes);
    }
}
