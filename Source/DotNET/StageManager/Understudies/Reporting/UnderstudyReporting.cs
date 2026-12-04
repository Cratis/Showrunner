// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Where an Understudy publishes what happened to its backups so it reaches the operator of the product: the outbox of an event store of the Chronicle it backs up.
/// That Chronicle's link to the operator carries them; Stage Manager never dials, and nothing is exposed for the operator to call.
/// </summary>
public class UnderstudyReporting
{
    /// <summary>
    /// Gets or sets the event store whose outbox the facts are appended to.
    /// </summary>
    [Required]
    [Description("The event store of the Chronicle whose outbox the facts are appended to. It is the one the link to the operator carries.")]
    public string EventStore { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the namespace of the event store.
    /// </summary>
    [Description("The namespace of the event store. Defaults to Default.")]
    public string Namespace { get; set; } = "Default";

    /// <summary>
    /// Gets or sets the audience the facts are addressed to.
    /// </summary>
    [Description("The audience the facts are addressed to, when the Chronicle's outbox is shared by more than one reader. Empty addresses no one in particular.")]
    public string OperatorAudience { get; set; } = string.Empty;
}
