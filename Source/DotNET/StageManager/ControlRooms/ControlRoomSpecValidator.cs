// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Decides whether a <see cref="ControlRoom"/> may be acted on at all. The controller, the tunnels and the dispatcher ask the same question, so a
/// resource that is reported invalid never gets a tunnel and never runs anything.
/// </summary>
public static class ControlRoomSpecValidator
{
    /// <summary>
    /// Gets what is wrong with a control room, or null when nothing is.
    /// </summary>
    /// <param name="controlRoom">The control room.</param>
    /// <param name="options">The <see cref="ControlRoomOptions"/>.</param>
    /// <returns>The problem, in words a person can act on, or null.</returns>
    public static string? Problem(ControlRoom controlRoom, ControlRoomOptions options)
    {
        var spec = controlRoom.Spec;
        if (!string.IsNullOrWhiteSpace(spec.Endpoint)
            && (!Uri.TryCreate(spec.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps || endpoint.UserInfo.Length > 0))
        {
            return "The endpoint must be an https address.";
        }

        var unknown = spec.AllowedOperations.FirstOrDefault(_ => !ControlRoomOperations.All.Contains(_, StringComparer.Ordinal));
        if (unknown is not null)
        {
            return $"'{unknown}' is not an operation.";
        }

        foreach (var rule in spec.Capabilities)
        {
            if (!ControlRoomCapabilities.IsKnown(rule.Capability))
            {
                return $"'{rule.Capability}' is not a capability, or a family of them.";
            }

            var holder = rule.Holders.FirstOrDefault(_ => !ControlRoomGrantKinds.Holders.Contains(_, StringComparer.Ordinal));
            if (holder is not null)
            {
                return $"'{holder}' is not a kind of holder. Use session, journey or person.";
            }

            if (rule.MaximumMinutes < 0)
            {
                return $"The longest a grant of '{rule.Capability}' may last cannot be negative.";
            }
        }

        if (spec.MaximumActiveGrants < 0)
        {
            return "The most active grants cannot be negative.";
        }

        foreach (var name in new[] { spec.CertificateSecretName, spec.EnrollmentSecretName })
        {
            if (!string.IsNullOrEmpty(name) && !IsName(name))
            {
                return $"'{name}' is not the name of a Secret.";
            }
        }

        // A control room acts with the operator's rights, which reach every managed namespace. Whoever may declare one in a namespace must not
        // thereby reach the others: only the installation's own control rooms, declared beside the operator, name other namespaces.
        var own = controlRoom.Metadata.NamespaceProperty;
        var elsewhere = spec.Namespaces.FirstOrDefault(_ => !string.Equals(_, own, StringComparison.Ordinal));
        if (elsewhere is null)
        {
            return null;
        }

        if (!IsLabel(elsewhere))
        {
            return $"'{elsewhere}' is not the name of a namespace.";
        }

        var installations = options.OperatorNamespace.Length > 0 && string.Equals(own, options.OperatorNamespace, StringComparison.Ordinal);
        return installations || options.CrossNamespace
            ? null
            : $"A control room outside the operator's namespace acts in its own namespace only, so it cannot name '{elsewhere}'. Declare it in the operator's namespace, or set controlRooms.crossNamespace in the chart.";
    }

    /// <summary>
    /// Whether a value is a DNS label, which the name of a namespace is.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsLabel(string? value) => value is { Length: > 0 and <= 63 } && IsName(value) && !value.Contains('.', StringComparison.Ordinal);

    /// <summary>
    /// Whether a value is a DNS subdomain name, which the name of a workload or a Secret is. Nothing that could address another path of the cluster's API passes.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsName(string? value) =>
        value is { Length: > 0 and <= 253 } && value.Split('.').All(part => part.Length > 0 && IsNameCharacter(part[0]) && part[0] != '-' && part[^1] != '-' && part.All(IsNameCharacter));

    static bool IsNameCharacter(char character) => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-';
}
