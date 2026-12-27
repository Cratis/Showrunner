// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Resources;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The observed state of a grant.
/// </summary>
public class ControlRoomGrantStatus
{
    /// <summary>Gets or sets the state.</summary>
    [Description("Active, Revoked or Expired. A request is valid only while this is Active.")]
    public string State { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether write was revoked.</summary>
    [Description("Whether the write capabilities were revoked while the grant stays active for reading.")]
    public bool WriteRevoked { get; set; }

    /// <summary>Gets or sets when it was last used.</summary>
    [Description("When a request last ran under the grant.")]
    public DateTimeOffset? LastUsed { get; set; }

    /// <summary>Gets or sets the state the control plane was last told.</summary>
    [Description("The state last reported to the control plane, so that only a change is reported.")]
    public string Reported { get; set; } = string.Empty;

    /// <summary>Gets or sets the proofs already run.</summary>
    [Description("The request ids already run under the grant, until their proofs would have expired. Kept so that a proof is good for one delivery even across a restart.")]
    public IDictionary<string, DateTimeOffset> SeenProofs { get; set; } = new Dictionary<string, DateTimeOffset>();

    /// <summary>Gets or sets what was minted for the grant.</summary>
    [Description("The credentials and pods minted for the grant. They are owned by the grant and removed with it.")]
    public IList<string> Minted { get; set; } = [];

    /// <summary>Gets or sets the conditions.</summary>
    [Description("The conditions that describe the resource.")]
    public IList<ResourceCondition> Conditions { get; set; } = [];
}
