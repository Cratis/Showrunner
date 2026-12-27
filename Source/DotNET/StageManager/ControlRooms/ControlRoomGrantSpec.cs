// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The desired state of a grant: what the control plane signed.
/// </summary>
public class ControlRoomGrantSpec
{
    /// <summary>Gets or sets the name of the control room the grant belongs to.</summary>
    [Description("The name of the ControlRoom, in this namespace, the grant is for.")]
    public string ControlRoomRef { get; set; } = string.Empty;

    /// <summary>Gets or sets what the grant is bound to.</summary>
    [Description("What the grant is bound to: session, journey or person.")]
    public string HolderKind { get; set; } = string.Empty;

    /// <summary>Gets or sets the id of the holder.</summary>
    [Description("The id of the session, journey or person that holds the grant. When it ends, the control plane revokes the grant.")]
    public string HolderId { get; set; } = string.Empty;

    /// <summary>Gets or sets the agent acting.</summary>
    [Description("The agent or harness acting for the person, such as claude-code. Empty when a person acts directly.")]
    public string Actor { get; set; } = string.Empty;

    /// <summary>Gets or sets the person the work is done for.</summary>
    [Description("An opaque id of the person the work is done for.")]
    public string OnBehalfOf { get; set; } = string.Empty;

    /// <summary>Gets or sets what the grant gives.</summary>
    [Description("What the grant gives: capabilities, the targets they reach and their limits.")]
    public IList<ControlRoomGrantedCapabilitySpec> Capabilities { get; set; } = [];

    /// <summary>Gets or sets when the grant ends.</summary>
    [Description("When the grant ends. Absent means it lasts as long as its holder.")]
    public DateTimeOffset? NotAfter { get; set; }

    /// <summary>Gets or sets when it was issued.</summary>
    [Description("When the grant was issued.")]
    public DateTimeOffset IssuedAt { get; set; }

    /// <summary>Gets or sets who issued it.</summary>
    [Description("An opaque id of the person who decided to give the grant.")]
    public string IssuedBy { get; set; } = string.Empty;

    /// <summary>Gets or sets who approved it.</summary>
    [Description("An opaque id of the second person who approved the grant, where the environment's policy asks for one.")]
    public string ApprovedBy { get; set; } = string.Empty;

    /// <summary>Gets or sets why.</summary>
    [Description("Why the grant was given, in words for the people who own the environment.")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Gets or sets the identity of the environment.</summary>
    [Description("The identity of the environment the control plane signed the grant for.")]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Gets or sets the signature.</summary>
    [Description("The grant as the control plane signed it.")]
    public string Signature { get; set; } = string.Empty;
}
