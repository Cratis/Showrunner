// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Availability.Suspensions;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_ApplicationParts;

/// <summary>
/// The engine discovered a module, a command and a query; the manifest lists them again, a screen, a part it cannot tell the
/// kind of, a read model and a path that is not valid.
/// </summary>
public class when_telling_their_kinds : Specification
{
    IReadOnlyList<DeclaredPart> _parts;

    void Because() => _parts = ApplicationParts.From(
        [
            new PartEntry(PartEntry.ModuleKind, "Billing", "Billing"),
            new PartEntry(PartEntry.PartKind, "Billing/Invoices/Ledger.Billing.Invoices.AddInvoice", "AddInvoice"),
            new PartEntry("Screen", "Billing/Overview", "Overview"),
            new PartEntry(PartEntry.PartKind, "Billing/Unknown", "Unknown"),
            new PartEntry("ReadModel", "Billing/Totals", "Totals"),
            new PartEntry("Screen", "Billing/ has space", "Broken")
        ],
        [
            new PartEntry(PartEntry.ModuleKind, "Billing", "Billing"),
            new PartEntry(PartEntry.PartKind, "Billing/Invoices/Ledger.Billing.Invoices.AddInvoice", "AddInvoice"),
            new PartEntry(PartEntry.PartKind, "Billing/Invoices/Ledger.Billing.Invoices.Invoices", "Invoices")
        ],
        new Dictionary<string, DeclaredPartKind>
        {
            ["Billing/Invoices/Ledger.Billing.Invoices.AddInvoice"] = DeclaredPartKind.Command,
            ["Billing/Invoices/Ledger.Billing.Invoices.Invoices"] = DeclaredPartKind.Query
        });

    [Fact] void should_list_each_part_once_in_the_order_of_their_paths() => _parts.Select(part => part.Path.Value).ShouldEqual(["Billing", "Billing/Invoices/Ledger.Billing.Invoices.AddInvoice", "Billing/Invoices/Ledger.Billing.Invoices.Invoices", "Billing/Overview", "Billing/Totals"]);
    [Fact] void should_tell_their_kinds() => _parts.Select(part => part.Kind).ShouldEqual([DeclaredPartKind.Module, DeclaredPartKind.Command, DeclaredPartKind.Query, DeclaredPartKind.Screen, DeclaredPartKind.Query]);
    [Fact] void should_keep_their_names() => _parts.Select(part => part.Name).ShouldEqual(["Billing", "AddInvoice", "Invoices", "Overview", "Totals"]);
}
#endif
