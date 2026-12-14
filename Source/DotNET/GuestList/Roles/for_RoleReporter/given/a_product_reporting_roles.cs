// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Collections.Immutable;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.Events;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.GuestList.Roles.for_RoleReporter.given;

public class a_product_reporting_roles : Specification
{
    protected EventStoreForTesting _eventStore;
    protected IImmutableList<AppendedEvent> _reported;

    /// <summary>
    /// Gets a product that declares a maintainer carrying a reader, and a command the maintainer may run.
    /// </summary>
    protected static RoleDeclarations MaintainerAndReader => Declares(
        [new DeclaredRole("Maintainer", "Runs the workspace", ["Reader"], false), new DeclaredRole("Reader")],
        [new DeclaredOperation("Command", "Workspaces.Rename", ["Maintainer"], [], [], false)]);

    /// <summary>
    /// Gets the facts reported, oldest first.
    /// </summary>
    protected IReadOnlyList<object> Facts => [.. _reported.Select(@event => @event.Content)];

    void Establish() => _eventStore = new();

    void Destroy() => _eventStore.Dispose();

    /// <summary>
    /// Describes what a product declares.
    /// </summary>
    /// <param name="roles">The roles.</param>
    /// <param name="operations">The operations.</param>
    /// <returns>The declarations.</returns>
    protected static RoleDeclarations Declares(DeclaredRole[] roles, DeclaredOperation[] operations) => new(roles, operations);

    /// <summary>
    /// Creates the reporter of some declarations, as one start of the product would.
    /// </summary>
    /// <param name="declarations">What the product declares.</param>
    /// <param name="environment">The environment reported from.</param>
    /// <returns>The reporter.</returns>
    protected static RoleReporter ReporterFor(RoleDeclarations declarations, string environment = "Staging")
    {
        var declared = new InMemoryDeclaredRoles();
        declared.Set(declarations.Roles, declarations.Operations);
        return new(declared, Options.Create(new GuestListOptions { OperatorAudience = "operator", Product = "ledger", Environment = environment }), Microsoft.Extensions.Logging.Abstractions.NullLogger<RoleReporter>.Instance);
    }

    /// <summary>
    /// Reads everything the product reported.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    protected async Task ReadReported() =>
        _reported = await _eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(EventSequenceNumber.First);
}
#endif
