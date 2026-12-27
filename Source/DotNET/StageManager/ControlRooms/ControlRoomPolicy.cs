// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What the owner of an environment allows, read from the spec of its control room. Admission of a grant and every request under one are checked
/// against it, so a rule that is tightened takes effect on grants already issued.
/// </summary>
public static class ControlRoomPolicy
{
    /// <summary>
    /// Gets the rule that applies to a capability.
    /// </summary>
    /// <param name="spec">The <see cref="ControlRoomSpec"/>.</param>
    /// <param name="capability">The capability name.</param>
    /// <returns>The rule that matches it most specifically, a rule made from <see cref="ControlRoomSpec.AllowedOperations"/> when there is none, or null when the capability is not offered.</returns>
    public static ControlRoomPolicyRule? RuleFor(ControlRoomSpec spec, string capability)
    {
        var rule = spec.Capabilities
            .Where(_ => ControlRoomCapabilities.Matches(_.Capability, capability))
            .OrderByDescending(Specificity)
            .FirstOrDefault();
        if (rule is not null)
        {
            return rule.Grantable
                ? new(true, rule.Holders.Count == 0 ? ControlRoomGrantKinds.Holders : [.. rule.Holders], rule.MaximumMinutes, rule.WithHolder, rule.Approval)
                : null;
        }

        var legacy = spec.AllowedOperations.Any(_ => ControlRoomCapabilities.Legacy.TryGetValue(_, out var name) && name == capability);
        return legacy ? new(true, ControlRoomGrantKinds.Holders, 0, true, false) : null;
    }

    /// <summary>
    /// Gets whether a capability is offered at all.
    /// </summary>
    /// <param name="spec">The <see cref="ControlRoomSpec"/>.</param>
    /// <param name="capability">The capability name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool Offers(ControlRoomSpec spec, string capability) => RuleFor(spec, capability) is not null;

    /// <summary>
    /// Checks whether a grant may be accepted.
    /// </summary>
    /// <param name="spec">The <see cref="ControlRoomSpec"/>.</param>
    /// <param name="grant">The grant.</param>
    /// <param name="otherActive">How many other grants are active now.</param>
    /// <param name="now">The time.</param>
    /// <returns>The error code of the refusal, one of <see cref="ControlRoomErrors"/>, or empty when it may be accepted.</returns>
    public static string Admit(ControlRoomSpec spec, ControlRoomGrantDefinition grant, int otherActive, DateTimeOffset now)
    {
        if (grant.Capabilities.Count == 0 || !ControlRoomGrantKinds.Holders.Contains(grant.HolderKind, StringComparer.Ordinal))
        {
            return ControlRoomErrors.InvalidRequest;
        }

        if ((!spec.AgentSessions && grant.Actor.Length > 0) || (spec.MaximumActiveGrants > 0 && otherActive >= spec.MaximumActiveGrants))
        {
            return ControlRoomErrors.PolicyDenied;
        }

        foreach (var granted in grant.Capabilities)
        {
            var named = ControlRoomCapabilities.All.Where(_ => ControlRoomCapabilities.Matches(granted.Name, _.Name)).ToList();
            if (named.Count == 0)
            {
                return ControlRoomErrors.PolicyDenied;
            }

            foreach (var capability in named)
            {
                var denied = Check(spec, grant, capability, now);
                if (denied.Length > 0)
                {
                    return denied;
                }
            }
        }

        return string.Empty;
    }

    static string Check(ControlRoomSpec spec, ControlRoomGrantDefinition grant, ControlRoomCapability capability, DateTimeOffset now)
    {
        var rule = RuleFor(spec, capability.Name);
        if (rule?.Holders.Contains(grant.HolderKind, StringComparer.Ordinal) != true)
        {
            return ControlRoomErrors.PolicyDenied;
        }

        if (grant.NotAfter is { } end)
        {
            if (end <= now || (rule.MaximumMinutes > 0 && end - now > TimeSpan.FromMinutes(rule.MaximumMinutes)))
            {
                return ControlRoomErrors.PolicyDenied;
            }
        }
        else if (!rule.WithHolder)
        {
            return ControlRoomErrors.PolicyDenied;
        }

        if (capability.Access != ControlRoomAccess.Write)
        {
            return string.Empty;
        }

        // Writing is a person's decision: someone issued it, and it was not the agent. Where the policy asks, someone else approved it too.
        if (grant.IssuedBy.Length == 0 || string.Equals(grant.IssuedBy, grant.Actor, StringComparison.Ordinal))
        {
            return ControlRoomErrors.WriteNeedsPerson;
        }

        var unapproved = rule.NeedsSecondApprover && (grant.ApprovedBy.Length == 0 || string.Equals(grant.ApprovedBy, grant.IssuedBy, StringComparison.Ordinal));
        return unapproved ? ControlRoomErrors.PolicyDenied : string.Empty;
    }

    /// <summary>
    /// Ranks a rule by how specifically it names a capability: an exact name beats a longer prefix, which beats a shorter one, which beats the star.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The rank, higher for a more specific rule.</returns>
    static int Specificity(ControlRoomCapabilityRule rule)
    {
        if (rule.Capability == "*")
        {
            return 0;
        }

        return rule.Capability.EndsWith(ControlRoomCapabilities.Wildcard, StringComparison.Ordinal) ? rule.Capability.Length : int.MaxValue;
    }
}
