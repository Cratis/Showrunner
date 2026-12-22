// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.Cue.when_recording_tour_progress;

internal sealed record ConcurrentRequests(IEnumerable<CommandResult> Results, IEnumerable<Type> Recorded)
{
    internal static async Task<ConcurrentRequests> Execute(CommandScenario<object> scenario, (object First, object Second) requests, Task firstRead)
    {
        var results = await Task.WhenAll(scenario.Execute(requests.First), ExecuteWhileFirstIsHeld());
        var recorded = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First);
        return new(results, recorded.Select(@event => @event.Content.GetType()).ToArray());

        async Task<CommandResult> ExecuteWhileFirstIsHeld()
        {
            await firstRead.WaitAsync(TimeSpan.FromSeconds(15));
            return await scenario.Execute(requests.Second);
        }
    }
}
#endif
