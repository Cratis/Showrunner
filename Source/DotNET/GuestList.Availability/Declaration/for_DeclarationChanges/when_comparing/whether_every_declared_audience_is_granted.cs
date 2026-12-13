// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.given;
using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Availability.Declaration.for_DeclarationChanges.when_comparing;

/// <summary>
/// The environment starts granting every declared audience to everyone, keeps doing so, and stops.
/// </summary>
public class whether_every_declared_audience_is_granted : declarations
{
    static readonly Declarations _granting = Declarations.None with { EveryDeclaredAudienceGranted = true };

    IReadOnlyList<object> _started;
    IReadOnlyList<object> _kept;
    IReadOnlyList<object> _stopped;

    void Because()
    {
        _started = Between(Declarations.None, _granting);
        _kept = Between(_granting, _granting);
        _stopped = Between(_granting, Declarations.None);
    }

    [Fact] void should_say_it_starts() => _started.ShouldContainOnly(new EveryDeclaredAudienceGranted(_product, _environment));
    [Fact] void should_say_nothing_while_it_keeps_doing_so() => _kept.ShouldBeEmpty();
    [Fact] void should_say_it_stops() => _stopped.ShouldContainOnly(new EveryDeclaredAudienceNoLongerGranted(_product, _environment));
}
#endif
