// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Availability.Audiences;
using Cratis.Arc.Availability.Suspensions;
using Cratis.Showrunner.GuestList.Availability.given;
using Cratis.Showrunner.GuestList.Availability.Rehearsals;
using Cratis.Showrunner.GuestList.Holding;
using Cratis.Showrunner.GuestList.Querying;
using Microsoft.Extensions.Logging.Abstractions;
using RehearsalName = Cratis.Showrunner.GuestList.Contracts.Audiences.RehearsalName;

namespace Cratis.Showrunner.GuestList.Availability.for_GuestListSuspensionSource;

/// <summary>
/// A request that runs in a rehearsal also gets what an operator decided about parts for that rehearsal, at the engine's
/// rehearsal level. A request in production gets nothing of any rehearsal, and an engine without a rehearsal level is fed
/// nothing of one: a rehearsal's resume is never taken for a decision about production.
/// </summary>
public class when_a_request_runs_in_a_rehearsal : Specification
{
    const AudienceLevel RehearsalLevel = (AudienceLevel)3;
    static readonly DateTimeOffset DecidedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    static readonly AudienceSubject InStaging = new(null, null, IsSystem: true);
    static readonly AudienceSubject InProduction = new(null, null, IsSystem: true) { SystemClientId = "crm-sync" };

    IPartSuspensions _suspensions;
    IReadOnlyCollection<PartSuspensionDecision> _inTheRehearsal;
    IReadOnlyCollection<PartSuspensionDecision> _inProduction;
    IReadOnlyCollection<PartSuspensionDecision> _withoutARehearsalLevel;

    void Establish()
    {
        _suspensions = Substitute.For<IPartSuspensions>();
        _suspensions.ForSystem(Arg.Any<CancellationToken>()).Returns([]);
        _suspensions.ForRehearsal(new RehearsalName("Staging"), Arg.Any<CancellationToken>()).Returns([new PartDecision("Fleet/Reports", true, DecidedAt)]);
    }

    async Task Because()
    {
        _inTheRehearsal = await Source(RehearsalLevel).GetDecisions(InStaging);
        _inProduction = await Source(RehearsalLevel).GetDecisions(InProduction);
        _withoutARehearsalLevel = await Source(null).GetDecisions(InStaging);
    }

    [Fact] void should_add_the_rehearsals_decisions_at_the_rehearsal_level() => _inTheRehearsal.ShouldContainOnly(new PartSuspensionDecision("Fleet/Reports", RehearsalLevel, true, DecidedAt));
    [Fact] void should_give_a_request_in_production_nothing_of_a_rehearsal() => _inProduction.ShouldBeEmpty();
    [Fact] void should_feed_nothing_of_a_rehearsal_to_an_engine_without_a_rehearsal_level() => _withoutARehearsalLevel.ShouldBeEmpty();

    GuestListSuspensionSource Source(AudienceLevel? level)
    {
        var rehearsals = Substitute.For<IRequestRehearsal>();
        rehearsals.Level.Returns(level);
        rehearsals.Of(InStaging).Returns(new RehearsalName("Staging"));
        rehearsals.Of(InProduction).Returns(RehearsalName.NotSet);
        return new(_suspensions, new AudienceChangeFeed(new a_clock(), NullLogger<AudienceChangeFeed>.Instance), rehearsals);
    }
}
#endif
