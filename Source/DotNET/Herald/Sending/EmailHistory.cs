// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Sending;

/// <summary>
/// What the event log says about one email: whether it is queued, how often it failed, when to try next and whether it is settled.
/// </summary>
/// <param name="Queued">The queued fact, when the email was queued.</param>
/// <param name="Failures">The highest failed attempt.</param>
/// <param name="NextAttemptAt">When the last failure said to try again.</param>
/// <param name="Settled">Whether the email was sent or failed for good.</param>
/// <param name="Started">The highest attempt an instance has taken.</param>
/// <param name="StartedAt">When that attempt was taken.</param>
sealed record EmailHistory(EmailQueued? Queued, int Failures, DateTimeOffset? NextAttemptAt, bool Settled, int Started = 0, DateTimeOffset? StartedAt = null)
{
    /// <summary>
    /// Gets the attempt that is the next to take: one after the last that failed, or after the last that was taken and abandoned.
    /// </summary>
    public int NextAttempt => Math.Max(Failures, Started) + 1;

    /// <summary>
    /// Tells whether an instance holds the email: it took an attempt that has no outcome yet and has not expired.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <param name="timeout">How long an attempt is left to finish.</param>
    /// <returns>True when another delivery is under way.</returns>
    public bool IsBeingDeliveredAt(DateTimeOffset now, TimeSpan timeout) => Started > Failures && StartedAt + timeout > now;

    /// <summary>
    /// Reads the history of one email from the event log.
    /// </summary>
    /// <param name="store">The event store the email is queued in.</param>
    /// <param name="about">Whatever the email is about.</param>
    /// <param name="id">The email.</param>
    /// <returns>The <see cref="EmailHistory"/>.</returns>
    public static async Task<EmailHistory> Read(IEventStore store, EventSourceId about, EmailId id)
    {
        var appended = await store.EventLog.GetForEventSourceIdAndEventTypes(
            about,
            [
                store.EventTypes.GetEventTypeFor(typeof(EmailQueued)),
                store.EventTypes.GetEventTypeFor(typeof(EmailAttemptStarted)),
                store.EventTypes.GetEventTypeFor(typeof(EmailAttemptFailed)),
                store.EventTypes.GetEventTypeFor(typeof(EmailSent)),
                store.EventTypes.GetEventTypeFor(typeof(EmailFailed))
            ]);

        return Fold(appended.Select(item => (item.Content, item.Context.Occurred)), id);
    }

    static EmailHistory Fold(IEnumerable<(object Content, DateTimeOffset Occurred)> appended, EmailId id)
    {
        EmailQueued? queued = null;
        var failures = 0;
        DateTimeOffset? next = null;
        var settled = false;
        var started = 0;
        DateTimeOffset? startedAt = null;
        foreach (var (content, occurred) in appended)
        {
            switch (content)
            {
                case EmailQueued found when found.EmailId == id:
                    queued = found;
                    break;
                case EmailAttemptStarted taken when taken.EmailId == id && taken.Attempt >= started:
                    started = taken.Attempt;
                    startedAt = occurred;
                    break;
                case EmailAttemptFailed failed when failed.EmailId == id:
                    failures = Math.Max(failures, failed.Attempt);
                    next = failed.NextAttemptAt;
                    break;
                case EmailSent sent when sent.EmailId == id:
                case EmailFailed failedForGood when failedForGood.EmailId == id:
                    settled = true;
                    break;
            }
        }

        return new(queued, failures, next, settled, started, startedAt);
    }
}
