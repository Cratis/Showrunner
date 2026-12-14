// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// Reports the roles a product declares, and what its commands and queries require, to the operator: one fact per change.
/// </summary>
/// <remarks>
/// It compares what <see cref="IDeclaredRoles"/> declares now with what the product last reported for its environment, read
/// back from its own outbox, and appends the difference. A restart, a second instance or a build that declares the same
/// reports nothing again; two instances starting together append the same facts once.
/// </remarks>
/// <param name="declared">The source of what the product declares.</param>
/// <param name="options">The <see cref="GuestListOptions"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
[Singleton]
public class RoleReporter(IDeclaredRoles declared, IOptions<GuestListOptions> options, ILogger<RoleReporter> logger)
{
    /// <summary>
    /// Reports to the outbox of an event store what changed since the product last reported.
    /// </summary>
    /// <param name="eventStore">The product's event store.</param>
    /// <returns>What reporting came to.</returns>
    /// <exception cref="RolesNotReported">The facts could not be appended.</exception>
    public async Task<RoleReport> Report(IEventStore eventStore)
    {
        var product = options.Value.Product;
        var environment = options.Value.Environment;
        var outbox = eventStore.GetEventSequence(EventSequenceId.Outbox);
        var reported = await outbox.GetForEventSourceIdAndEventTypes(product.Value, [.. ReportedRoles.Facts.Select(eventStore.EventTypes.GetEventTypeFor)]);
        var last = ReportedRoles.From(reported.Select(@event => @event.Content), environment);
        var current = declared.Current;

        var changes = RoleChanges.Between(product, environment, last, current);
        if (changes.Count == 0)
        {
            if (current.IsEmpty)
            {
                logger.NoRolesDeclared(product);
                return RoleReport.NothingDeclared;
            }

            logger.RolesUnchanged(product);
            return RoleReport.Unchanged;
        }

        var key = new IdempotencyKey($"guestlist-roles-{Fingerprint(changes)}-{(reported.Count > 0 ? reported[^1].Context.SequenceNumber.Value.ToString() : "first")}");
        using var routing = string.IsNullOrWhiteSpace(options.Value.OperatorAudience) ? null : EventTags.Audience(options.Value.OperatorAudience);
        var result = await outbox.AppendManyOnce(product.Value, changes, key);
        if (result.AllAlreadyAppended || result.HasIdempotencyConflicts)
        {
            // Another instance reported the same changes over the same last report.
            logger.RolesUnchanged(product);
            return RoleReport.Unchanged;
        }

        if (!result.IsSuccess)
        {
            throw new RolesNotReported(product, result);
        }

        logger.RolesReported(product, environment.Value, changes.Count);
        return RoleReport.Reported;
    }

    static string Fingerprint(IEnumerable<object> changes) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', changes.Select(change => $"{change.GetType().Name}{JsonSerializer.Serialize(change, change.GetType())}")))));
}
