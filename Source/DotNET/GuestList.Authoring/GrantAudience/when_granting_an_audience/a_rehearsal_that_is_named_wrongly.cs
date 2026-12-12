// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Authoring.given;

namespace Cratis.Showrunner.GuestList.Authoring.GrantAudience.when_granting_an_audience;

/// <summary>
/// A rehearsal grant names a rehearsal that can be one and nothing else, and only a rehearsal grant names a rehearsal.
/// Anything else is refused, so a grant to a rehearsal is never written as a grant in production.
/// </summary>
public class a_rehearsal_that_is_named_wrongly : a_guest_list_command<GrantAudience>
{
    CommandResult _withoutRehearsal;
    CommandResult _namingProduction;
    CommandResult _withAnInvalidName;
    CommandResult _namingATenant;
    CommandResult _namingASystem;
    CommandResult _systemNamingARehearsal;
    CommandResult _tenantNamingARehearsal;

    async Task Because()
    {
        _withoutRehearsal = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.Plus));
        _namingProduction = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.Plus, Rehearsal: "Production"));
        _withAnInvalidName = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.Plus, Rehearsal: "partner test"));
        _namingATenant = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Rehearsal, Guests.Acme, UserId.NotSet, Guests.Plus, Rehearsal: Guests.Staging));
        _namingASystem = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Rehearsal, TenantId.NotSet, UserId.NotSet, Guests.Plus, Guests.Crm, SystemKind.Mcp, Guests.Staging));
        _systemNamingARehearsal = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.System, TenantId.NotSet, UserId.NotSet, Guests.Plus, Rehearsal: Guests.Staging));
        _tenantNamingARehearsal = await _scenario.Execute(new GrantAudience(Guests.Product, AudienceLevel.Tenant, Guests.Acme, UserId.NotSet, Guests.Plus, Rehearsal: Guests.Staging));
    }

    [Fact] void should_refuse_a_rehearsal_grant_without_a_rehearsal() => _withoutRehearsal.ShouldNotBeSuccessful();
    [Fact] void should_refuse_production_as_a_rehearsal() => _namingProduction.ShouldNotBeSuccessful();
    [Fact] void should_refuse_a_name_that_cannot_be_a_rehearsal() => _withAnInvalidName.ShouldNotBeSuccessful();
    [Fact] void should_refuse_a_rehearsal_grant_naming_a_tenant() => _namingATenant.ShouldNotBeSuccessful();
    [Fact] void should_refuse_a_rehearsal_grant_naming_a_system() => _namingASystem.ShouldNotBeSuccessful();
    [Fact] void should_refuse_a_system_grant_naming_a_rehearsal() => _systemNamingARehearsal.ShouldNotBeSuccessful();
    [Fact] void should_refuse_a_tenant_grant_naming_a_rehearsal() => _tenantNamingARehearsal.ShouldNotBeSuccessful();
    [Fact] void should_not_append_anything() => _scenario.AppendedEvents.ShouldBeEmpty();
}
#endif
