// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.GuestList.Authoring.given;

/// <summary>
/// The product, tenants, users and audiences the specifications use, and the decisions they seed.
/// </summary>
public static class Guests
{
    /// <summary>
    /// The product the operator decides for.
    /// </summary>
    public static readonly Product Product = "ledger";

    /// <summary>
    /// A tenant of the product.
    /// </summary>
    public static readonly TenantId Acme = "acme";

    /// <summary>
    /// Another tenant of the product.
    /// </summary>
    public static readonly TenantId Globex = "globex";

    /// <summary>
    /// A user of <see cref="Acme"/>.
    /// </summary>
    public static readonly UserId Alice = "alice";

    /// <summary>
    /// A system that calls the product.
    /// </summary>
    public static readonly SystemClientId Crm = "crm-sync";

    /// <summary>
    /// Another system that calls the product.
    /// </summary>
    public static readonly SystemClientId Reports = "reports-mcp";

    /// <summary>
    /// A rehearsal of the product.
    /// </summary>
    public static readonly RehearsalName Staging = "Staging";

    /// <summary>
    /// An audience.
    /// </summary>
    public static readonly AudienceName Plus = "Plus";

    /// <summary>
    /// Another audience.
    /// </summary>
    public static readonly AudienceName Preview = "Preview";

    /// <summary>
    /// A part the specifications suspend: a feature.
    /// </summary>
    public static readonly PartPath FleetReports = "Fleet/Reports";

    /// <summary>
    /// The part of the specifications that is suspended for tenant Acme.
    /// </summary>
    public static readonly PartSuspensionDecided TenantSuspension = new(SuspensionLevel.Tenant, Acme, UserId.NotSet, FleetReports);

    /// <summary>
    /// The part of the specifications that is suspended for the system.
    /// </summary>
    public static readonly PartSuspensionDecided SystemSuspension = new(SuspensionLevel.System, TenantId.NotSet, UserId.NotSet, FleetReports);

    /// <summary>
    /// The part of the specifications that is suspended for the rehearsal <see cref="Staging"/>.
    /// </summary>
    public static readonly PartSuspensionDecided RehearsalSuspension = new(SuspensionLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, FleetReports, Staging);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to <see cref="Acme"/>.
    /// </summary>
    public static readonly AudienceGrantDecided TenantGrant = new(AudienceLevel.Tenant, Acme, UserId.NotSet, Plus, SystemClientId.NotSet, SystemKind.None);

    /// <summary>
    /// The decision that withdraws <see cref="Plus"/> from <see cref="Acme"/>.
    /// </summary>
    public static readonly AudienceWithdrawalDecided TenantWithdrawal = new(AudienceLevel.Tenant, Acme, UserId.NotSet, Plus, SystemClientId.NotSet, SystemKind.None);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to <see cref="Alice"/> of <see cref="Acme"/>.
    /// </summary>
    public static readonly AudienceGrantDecided UserGrant = new(AudienceLevel.User, Acme, Alice, Plus, SystemClientId.NotSet, SystemKind.None);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to the system.
    /// </summary>
    public static readonly AudienceGrantDecided SystemGrant = new(AudienceLevel.System, TenantId.NotSet, UserId.NotSet, Plus, SystemClientId.NotSet, SystemKind.None);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to the rehearsal <see cref="Staging"/>.
    /// </summary>
    public static readonly AudienceGrantDecided RehearsalGrant = new(AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Plus, SystemClientId.NotSet, SystemKind.None, Staging);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to the system <see cref="Crm"/>.
    /// </summary>
    public static readonly AudienceGrantDecided CrmGrant = new(AudienceLevel.NamedSystem, TenantId.NotSet, UserId.NotSet, Plus, Crm, SystemKind.Mcp);

    /// <summary>
    /// The decision that grants <see cref="Plus"/> to the system <see cref="Reports"/>.
    /// </summary>
    public static readonly AudienceGrantDecided ReportsGrant = new(AudienceLevel.NamedSystem, TenantId.NotSet, UserId.NotSet, Plus, Reports, SystemKind.Api);

    /// <summary>
    /// The decision that withdraws <see cref="Plus"/> from the system <see cref="Crm"/>.
    /// </summary>
    public static readonly AudienceWithdrawalDecided CrmWithdrawal = new(AudienceLevel.NamedSystem, TenantId.NotSet, UserId.NotSet, Plus, Crm, SystemKind.Mcp);
}
#endif
