// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Resources;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The observed state of a control room.
/// </summary>
public class ControlRoomStatus
{
    /// <summary>
    /// Gets or sets the conditions that describe the resource.
    /// </summary>
    [Description("The conditions that describe the resource.")]
    public IList<ResourceCondition> Conditions { get; set; } = [];

    /// <summary>
    /// Gets or sets the identity in the certificate the control room holds.
    /// </summary>
    [Description("The identity in the certificate the control room holds. Empty until the enrollment is redeemed.")]
    public string Identity { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the certificate expires.
    /// </summary>
    [Description("When the certificate expires. It is renewed once half of its lifetime has passed.")]
    public DateTimeOffset? CertificateNotAfter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the tunnel is open now.
    /// </summary>
    [Description("Whether the tunnel to the control plane is open.")]
    public bool Connected { get; set; }

    /// <summary>
    /// Gets or sets when the tunnel was last open.
    /// </summary>
    [Description("When the tunnel was last open.")]
    public DateTimeOffset? LastConnected { get; set; }
}
