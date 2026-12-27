// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Which verbs of the Chronicle CLI read and which write, so that <c>chronicle.read</c> is told from <c>chronicle.write</c> in the one tool that serves both.
/// What the CLI does not list here is refused: a verb has to be known to be allowed.
/// </summary>
public static class ControlRoomChronicleVerbs
{
    static readonly HashSet<string> _reads = new(StringComparer.Ordinal)
    {
        "event-stores list", "event-stores get",
        "namespaces list", "namespaces get",
        "event-types list", "event-types get",
        "events get", "events list", "events tail", "events count",
        "observers list", "observers get", "observers failed-partitions",
        "failed-partitions list", "failed-partitions get",
        "jobs list", "jobs get",
        "projections list", "projections get",
        "read-models list", "read-models get", "read-models instances",
        "identities list", "identities get",
        "recommendations list", "recommendations get"
    };

    static readonly HashSet<string> _writes = new(StringComparer.Ordinal)
    {
        "observers replay", "observers replay-partition", "observers retry-partition", "observers clear-quarantine",
        "jobs resume", "jobs stop",
        "recommendations perform", "recommendations ignore",
        "subscriptions add", "subscriptions remove"
    };

    static readonly HashSet<string> _optionsWithValues = new(StringComparer.Ordinal)
    {
        "--event-store", "-e", "--namespace", "-n", "--server", "--context", "--output", "-o", "--limit", "--page"
    };

    /// <summary>
    /// What a command of the Chronicle CLI does.
    /// </summary>
    /// <param name="arguments">The arguments after the name of the program.</param>
    /// <returns>The kind, and the name of the thing it acts on when it has one, such as an observer.</returns>
    public static ControlRoomChronicleCommand Classify(IReadOnlyList<string> arguments)
    {
        if (arguments.Any(HasShellSyntax))
        {
            return new(ControlRoomChronicleKind.Forbidden, string.Empty);
        }

        var positional = new List<string>();
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (argument.StartsWith('-'))
            {
                if (_optionsWithValues.Contains(argument))
                {
                    i++;
                }

                continue;
            }

            positional.Add(argument);
        }

        if (positional.Count < 2)
        {
            return new(ControlRoomChronicleKind.Forbidden, string.Empty);
        }

        var verb = positional[0] + " " + positional[1];
        var subject = positional.Count > 2 ? positional[2] : string.Empty;
        if (_reads.Contains(verb))
        {
            return new(ControlRoomChronicleKind.Read, subject);
        }

        return _writes.Contains(verb) ? new(ControlRoomChronicleKind.Write, subject) : new(ControlRoomChronicleKind.Forbidden, string.Empty);
    }

    /// <summary>
    /// Decides whether a command may run under a grant.
    /// </summary>
    /// <param name="arguments">The arguments of the command.</param>
    /// <param name="granted">What the grant gives for the Chronicle capabilities.</param>
    /// <returns>The error code of the refusal, or empty when it may run.</returns>
    public static string Authorize(IReadOnlyList<string> arguments, IReadOnlyList<ControlRoomGrantedCapability> granted)
    {
        var command = Classify(arguments);
        switch (command.Kind)
        {
            case ControlRoomChronicleKind.Read:
                return granted.Any(_ => ControlRoomCapabilities.Matches(_.Name, "chronicle.read"))
                    ? string.Empty
                    : ControlRoomErrors.CapabilityNotGranted;

            case ControlRoomChronicleKind.Write:
                var writes = granted.Where(_ => ControlRoomCapabilities.Matches(_.Name, "chronicle.write")).ToList();
                if (writes.Count == 0)
                {
                    return ControlRoomErrors.CapabilityNotGranted;
                }

                // A target names an observer, an event store or the like, and the grant may pin it.
                return writes.Exists(_ => ControlRoomCapabilities.TargetMatches(_.Target.Contains('/', StringComparison.Ordinal) ? _.Target[(_.Target.LastIndexOf('/') + 1)..] : _.Target, command.Subject))
                    ? string.Empty
                    : ControlRoomErrors.TargetNotGranted;

            default:
                return ControlRoomErrors.CapabilityNotGranted;
        }
    }

    static bool HasShellSyntax(string argument) => argument.IndexOfAny([';', '|', '&', '`', '$', '>', '<', '\n', '\r']) >= 0;
}
