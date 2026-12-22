// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Arc.Chronicle.Commands;
using Cratis.Chronicle.Auditing;
using Cratis.Chronicle.Identities;
using Cratis.Showrunner.Cue.given;
using Cratis.Showrunner.Cue.Progress.FinishTour;

namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

/// <summary>
/// Immediately appended events carry the same context as returned events from the command.
/// </summary>
public class command_metadata : a_progressing_viewer<FinishTour>
{
    readonly BaseIdentityProvider _provider = new();
    readonly Identity _identity = new(People.Me.Value, "Tour viewer");
    IReadOnlyList<AppendedEvent> _events;
    string _sequenceId;

    IEnumerable<Causation> CommandCauses => _events.Select(@event => @event.Context.Causation.Last(cause => cause.Type == CommandCausation.Type));

    async Task Because()
    {
        // The in-process event log reads the identity from this execution flow.
        _provider.SetCurrentIdentity(_identity);
        try
        {
            _result = await _scenario.Execute(new FinishTour(EventModeling));
        }
        finally
        {
            _provider.ClearCurrentIdentity();
        }
        _sequenceId = _scenario.EventLog.Id.Value;
        _events = await _scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
    }

    [Fact] void should_succeed() => _result.ShouldBeSuccessful();

    [Fact] void should_record_two_events() => _events.Count.ShouldEqual(2);

    [Fact]
    void should_record_the_correlation_on_each_event() =>
        _events.Select(@event => @event.Context.CorrelationId).ShouldEqual(Enumerable.Repeat(_result.CorrelationId, _events.Count));

    [Fact]
    void should_record_the_identity_on_each_event() =>
        _events.Select(@event => @event.Context.CausedBy).ShouldEqual(Enumerable.Repeat(_identity, _events.Count));

    [Fact]
    void should_record_the_source_on_each_event() =>
        _events.Select(@event => @event.Context.EventSourceId.Value).ShouldEqual(Enumerable.Repeat(ViewerId.For(People.Me).Value, _events.Count));

    [Fact]
    void should_record_the_compliance_subject_on_each_event() =>
        _events.Select(@event => @event.Context.Subject).ShouldEqual(Enumerable.Repeat(ViewerId.SubjectOf(People.Me), _events.Count));

    [Fact]
    void should_record_the_command_type_in_each_causation() =>
        CommandCauses.Select(cause => cause.Properties[CommandCausation.CommandTypeFullNameProperty]).ShouldEqual(Enumerable.Repeat(typeof(FinishTour).FullName, _events.Count));

    [Fact]
    void should_record_the_event_sequence_in_each_causation() =>
        CommandCauses.Select(cause => cause.Properties[CommandCausation.EventSequenceIdProperty]).ShouldEqual(Enumerable.Repeat(_sequenceId, _events.Count));

    [Fact]
    void should_record_the_tour_in_each_causation() =>
        CommandCauses.Select(cause => cause.Properties["tour"]).ShouldEqual(Enumerable.Repeat(EventModeling.Value, _events.Count));
}
#endif
