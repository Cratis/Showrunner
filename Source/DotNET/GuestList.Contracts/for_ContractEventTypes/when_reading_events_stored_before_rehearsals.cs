// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;
using Cratis.Json;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Contracts.for_ContractEventTypes;

/// <summary>
/// The rehearsal was added to the events in place, so an event stored or published before it has no rehearsal at all. It
/// still reads, and reads as production.
/// </summary>
public class when_reading_events_stored_before_rehearsals : Specification
{
    const string StoredGrant = """{"product":"Ledger","level":0,"tenantId":"acme","userId":"","audience":"Preview","clientId":"","kind":0}""";

    const string StoredDeclaration = """{"product":"Ledger","environment":"Production","version":"1","origin":"model","everyDeclaredAudienceGranted":false,"audiences":[],"availabilities":[],"gates":[],"contextValues":[],"personas":[]}""";

    AudienceGranted _grant;
    AvailabilityDeclared _declaration;

    void Because()
    {
        _grant = JsonSerializer.Deserialize<AudienceGranted>(StoredGrant, Globals.JsonSerializerOptions)!;
        _declaration = JsonSerializer.Deserialize<AvailabilityDeclared>(StoredDeclaration, Globals.JsonSerializerOptions)!;
    }

    [Fact] void should_read_the_grant() => Assert.Equal(new AudienceName("Preview"), _grant.Audience);
    [Fact] void should_read_the_grant_as_one_for_no_rehearsal() => Assert.Null(_grant.Rehearsal);
    [Fact] void should_read_the_declaration() => Assert.Equal(new EnvironmentName("Production"), _declaration.Environment);
    [Fact] void should_read_the_declaration_as_one_that_declares_no_rehearsals() => Assert.Null(_declaration.Rehearsals);
    [Fact] void should_read_the_declaration_as_one_where_no_rehearsal_says_who_it_is_for() => Assert.Null(_declaration.RehearsalAccess);
}
#endif
