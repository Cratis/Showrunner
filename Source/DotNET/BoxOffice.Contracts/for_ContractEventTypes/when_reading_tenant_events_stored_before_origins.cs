// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;
using Cratis.Json;

namespace Cratis.Showrunner.BoxOffice.Contracts.for_ContractEventTypes;

public class when_reading_tenant_events_stored_before_origins : Specification
{
    const string StoredRegistration = """
        {"tenantId":"fjord-logistics","name":"Fjord Logistics","creator":{"identityProvider":"github","identityProviderSubject":"1001","name":"Ada Lovelace","email":"ada@fjord.example.com"},"creatorRole":"Maintainer"}
        """;
    const string StoredClosing = """{"tenantId":"fjord-logistics"}""";

    TenantRegistered _registered;
    TenantClosing _closing;

    void Because()
    {
        _registered = JsonSerializer.Deserialize<TenantRegistered>(StoredRegistration, Globals.JsonSerializerOptions)!;
        _closing = JsonSerializer.Deserialize<TenantClosing>(StoredClosing, Globals.JsonSerializerOptions)!;
    }

    [Fact] void should_read_the_registration() => _registered.TenantId.ShouldEqual(new TenantId("fjord-logistics"));
    [Fact] void should_read_the_registration_as_one_with_no_origin() => _registered.Origin.ShouldBeNull();
    [Fact] void should_read_the_closing_as_one_with_no_origin() => _closing.Origin.ShouldBeNull();
}
#endif
