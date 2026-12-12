// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Availability.Audiences;
using Cratis.Showrunner.GuestList.Availability.Rehearsals;
using Cratis.Showrunner.GuestList.Querying;
using Microsoft.Extensions.Logging.Abstractions;
using AudienceName = Cratis.Showrunner.GuestList.Contracts.Audiences.AudienceName;
using RehearsalName = Cratis.Showrunner.GuestList.Contracts.Audiences.RehearsalName;
using TenantId = Cratis.Showrunner.GuestList.Contracts.Audiences.TenantId;

namespace Cratis.Showrunner.GuestList.Availability.for_GuestListAudienceSource;

/// <summary>
/// A request that runs in a rehearsal also gets what an operator granted to that rehearsal, at the engine's rehearsal level.
/// A request in production gets nothing of any rehearsal, and an engine without a rehearsal level is fed nothing of one,
/// so a rehearsal's grant never widens production.
/// </summary>
public class when_a_request_runs_in_a_rehearsal : Specification
{
    const AudienceLevel RehearsalLevel = (AudienceLevel)3;
    static readonly AudienceSubject InStaging = new("acme", null);
    static readonly AudienceSubject InProduction = new("acme", "alice");

    IGuestList _guestList;
    IReadOnlyCollection<AudienceGrant> _inTheRehearsal;
    IReadOnlyCollection<AudienceGrant> _inProduction;
    IReadOnlyCollection<AudienceGrant> _withoutARehearsalLevel;

    void Establish()
    {
        _guestList = Substitute.For<IGuestList>();
        _guestList.ForSystem(Arg.Any<CancellationToken>()).Returns(Set());
        _guestList.ForSystemCaller(Arg.Any<Contracts.Audiences.SystemClientId>(), Arg.Any<CancellationToken>()).Returns(Set());
        _guestList.ForTenant(new TenantId("acme"), Arg.Any<CancellationToken>()).Returns(Set("Plus"));
        _guestList.ForUser(Arg.Any<TenantId>(), Arg.Any<Contracts.Audiences.UserId>(), Arg.Any<CancellationToken>()).Returns(Set());
        _guestList.ForRehearsal(new RehearsalName("Staging"), Arg.Any<CancellationToken>()).Returns(Set("Preview"));
    }

    async Task Because()
    {
        _inTheRehearsal = await Source(RehearsalLevel).GetGrants(InStaging);
        _inProduction = await Source(RehearsalLevel).GetGrants(InProduction);
        _withoutARehearsalLevel = await Source(null).GetGrants(InStaging);
    }

    [Fact] void should_add_the_rehearsals_grants_at_the_rehearsal_level() =>
        _inTheRehearsal.ShouldContainOnly(new AudienceGrant("Plus", AudienceLevel.Tenant), new AudienceGrant("Preview", RehearsalLevel));

    [Fact] void should_give_a_request_in_production_nothing_of_a_rehearsal() => _inProduction.ShouldContainOnly(new AudienceGrant("Plus", AudienceLevel.Tenant));
    [Fact] void should_feed_nothing_of_a_rehearsal_to_an_engine_without_a_rehearsal_level() => _withoutARehearsalLevel.ShouldContainOnly(new AudienceGrant("Plus", AudienceLevel.Tenant));

    static Task<IReadOnlySet<AudienceName>> Set(params string[] audiences) =>
        Task.FromResult<IReadOnlySet<AudienceName>>(audiences.Select(_ => new AudienceName(_)).ToHashSet());

    GuestListAudienceSource Source(AudienceLevel? level)
    {
        var rehearsals = Substitute.For<IRequestRehearsal>();
        rehearsals.Level.Returns(level);
        rehearsals.Of(InStaging).Returns(new RehearsalName("Staging"));
        rehearsals.Of(InProduction).Returns(RehearsalName.NotSet);
        return new(_guestList, new AudienceChangeFeed(new given.a_clock(), NullLogger<AudienceChangeFeed>.Instance), rehearsals);
    }
}
#endif
