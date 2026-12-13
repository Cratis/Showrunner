// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Arc.Availability;
using Cratis.Arc.Availability.Suspensions;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.GuestList.Availability.Rehearsals;
using Cratis.Showrunner.GuestList.Availability.Systems;
using Cratis.Showrunner.GuestList.Contracts.Availability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.GuestList.Availability.Declaration;

/// <summary>
/// Reports to the operator what the product declares, one fact per change: the parts of the application, what the model
/// declares, the rehearsals, the systems that call the product and whether every declared audience is granted to everyone.
/// </summary>
/// <remarks>
/// What was last reported is read from the facts in the product's own outbox, which never lag behind what was appended, and
/// only the differences are appended. A restart, a second instance or another build that declares the same reports nothing
/// again. While the model declares nothing, which is also how it reads before it is loaded, what it declared before is kept
/// as it was reported; the parts and the systems are reported all the same. It reads the <see cref="IAvailabilityManifest"/>
/// and what the application says, and nothing else: the engine decides what is available, and this only says what it was told.
/// </remarks>
/// <param name="manifest">The <see cref="IAvailabilityManifest"/> of the product.</param>
/// <param name="options">The <see cref="GuestListOptions"/>.</param>
/// <param name="availability">The <see cref="AvailabilityOptions"/> of the engine.</param>
/// <param name="logger">The <see cref="ILogger{AvailabilityReporter}"/>.</param>
/// <param name="rehearsals">The rehearsals the application declares, and who they are there for; none when not given.</param>
/// <param name="systems">The systems that call the product; none when not given.</param>
/// <param name="discovered">The parts the engine discovered in the application; only the ones the manifest lists when not given.</param>
[Singleton]
public class AvailabilityReporter(
    IAvailabilityManifest manifest,
    IOptions<GuestListOptions> options,
    AvailabilityOptions availability,
    ILogger<AvailabilityReporter> logger,
    IDeclaredRehearsals? rehearsals = null,
    IKnownSystems? systems = null,
    DiscoveredParts? discovered = null)
{
    /// <summary>
    /// Describes what the product declares now.
    /// </summary>
    /// <returns>The declarations.</returns>
    public Declarations Current()
    {
        var current = manifest.Current;
        return CurrentDeclarations.From(
            options.Value.Product,
            Environment(),
            current,
            availability.GrantAllDeclaredAudiences,
            ApplicationParts.From(current.Parts, discovered),
            systems?.Current ?? [],
            rehearsals?.Current ?? [],
            rehearsals?.Access ?? []);
    }

    /// <summary>
    /// Reports to the outbox of an event store what changed since the product last reported.
    /// </summary>
    /// <param name="eventStore">The product's event store.</param>
    /// <returns>What reporting came to.</returns>
    /// <exception cref="AvailabilityNotReported">The facts could not be appended.</exception>
    public async Task<AvailabilityReport> Report(IEventStore eventStore)
    {
        var product = options.Value.Product;
        var environment = Environment();
        var outbox = eventStore.GetEventSequence(EventSequenceId.Outbox);
        var reported = await outbox.GetForEventSourceIdAndEventTypes(product.Value, [.. ReportedDeclarations.Facts.Select(eventStore.EventTypes.GetEventTypeFor)]);
        var last = ReportedDeclarations.From(reported.Select(@event => @event.Content), environment);
        var current = Current();
        if (!current.DeclaresModel)
        {
            current = current.WithModelOf(last);
        }

        var changes = DeclarationChanges.Between(product, environment, last, current);
        if (changes.Count == 0)
        {
            if (current.IsEmpty)
            {
                logger.NothingDeclared(product);
                return AvailabilityReport.NothingDeclared;
            }

            logger.AvailabilityUnchanged(product);
            return AvailabilityReport.Unchanged;
        }

        var key = new IdempotencyKey($"guestlist-availability-{Fingerprint(changes)}-{(reported.Count > 0 ? reported[^1].Context.SequenceNumber.Value.ToString() : "first")}");
        using var routing = string.IsNullOrWhiteSpace(options.Value.OperatorAudience) ? null : EventTags.Audience(options.Value.OperatorAudience);
        var result = await outbox.AppendManyOnce(product.Value, changes, key);
        if (result.AllAlreadyAppended || result.HasIdempotencyConflicts)
        {
            // Another instance reported the same changes over the same last report.
            logger.AvailabilityUnchanged(product);
            return AvailabilityReport.Unchanged;
        }

        if (!result.IsSuccess)
        {
            throw new AvailabilityNotReported(product, result);
        }

        logger.AvailabilityReported(product, environment.Value, changes.Count);
        return AvailabilityReport.Reported;
    }

    static string Fingerprint(IEnumerable<object> changes) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', changes.Select(change => $"{change.GetType().Name}{JsonSerializer.Serialize(change, change.GetType())}")))));

    EnvironmentName Environment()
    {
        if (options.Value.Environment != EnvironmentName.NotSet)
        {
            return options.Value.Environment;
        }

        return string.IsNullOrWhiteSpace(availability.EnvironmentName) ? EnvironmentName.NotSet : new(availability.EnvironmentName);
    }
}
