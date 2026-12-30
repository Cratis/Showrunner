// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// How AuthProxy resolves the tenant of a request. Give a fixed tenant, an endpoint that lists the tenants of the signed-in person, or that they come from the Performance's Cratis Identity: one of them. Omit both to leave tenancy to AuthProxy's default.
/// </summary>
public class AuthProxyTenancySpec
{
    /// <summary>
    /// Gets or sets the fixed tenant every request resolves to.
    /// </summary>
    [Description("A fixed tenant every request resolves to, for a service that is not multi-tenant. Give this or tenantsEndpoint.")]
    public string? TenantId { get; set; }

    /// <summary>
    /// Gets or sets the endpoint that lists the tenants the signed-in person belongs to.
    /// </summary>
    [Description("The URL that lists the tenants the signed-in person belongs to: a person with one goes straight in, a person with several chooses, a person with none is refused. Give this or tenantId.")]
    public string? TenantsEndpoint { get; set; }

    /// <summary>
    /// Gets or sets whether the tenants a person may enter come from the Performance's own Cratis Identity.
    /// </summary>
    [Description("The tenants the signed-in person may enter come from the Performance's own Cratis Identity (identity.enabled): the operator points AuthProxy at the service, signed, with the same rules as its role authority, so the people of the owner tenant can enter every tenant when Identity says so. Replaces tenantId and tenantsEndpoint, which it excludes.")]
    public bool FromIdentity { get; set; }

    /// <summary>
    /// Gets or sets the key AuthProxy signs the call to the tenant endpoint with.
    /// </summary>
    [Description("Signs the call to tenantsEndpoint, which then verifies who asks, such as Cratis Identity. Omit to send it unsigned. Not for an endpoint on the application, which the signed hop already covers.")]
    public AuthProxySigning? ForwardedIdentity { get; set; }
}
