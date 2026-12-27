// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// What the owner of an environment allows for one capability, or a family of them.
/// </summary>
public class ControlRoomCapabilityRule
{
    /// <summary>
    /// Gets or sets the capability, or a glob of them.
    /// </summary>
    [Description("A capability such as 'pods.logs', or a family such as 'chronicle.*'. The most specific rule that matches a capability applies to it.")]
    public string Capability { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the capability may be granted at all.
    /// </summary>
    [Description("Whether the capability may be granted. Set it to false to take a capability out of a family that another rule allows.")]
    public bool Grantable { get; set; } = true;

    /// <summary>
    /// Gets or sets the kinds of holder it may be granted to.
    /// </summary>
    [Description("The holders it may be granted to: session, journey, person. Empty is all of them.")]
    public IList<string> Holders { get; set; } = [];

    /// <summary>
    /// Gets or sets the longest a grant of it may last.
    /// </summary>
    [Description("The longest, in minutes, that a grant of it may last when it has an end. Zero is no ceiling.")]
    public int MaximumMinutes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a grant may last as long as its holder.
    /// </summary>
    [Description("Whether a grant of it may last as long as its holder, without an end time.")]
    public bool WithHolder { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether a second person must approve a grant of it.
    /// </summary>
    [Description("Whether a second person, other than the one who issues the grant, must approve it.")]
    public bool Approval { get; set; }
}
