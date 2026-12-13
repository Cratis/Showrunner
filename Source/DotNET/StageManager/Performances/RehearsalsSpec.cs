// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Whether people can select a rehearsal of the application, a stage the application declares inside the same deployment, and set availability overrides in it.
/// A rehearsal travels only over the signed hop, so setting any of these makes AuthProxy sign forwarded identity to the application over HTTPS.
/// </summary>
public class RehearsalsSpec
{
    /// <summary>
    /// Gets or sets whether the operator lock in AuthProxy is open.
    /// </summary>
    [Description("The operator lock in AuthProxy: whether rehearsals and availability overrides can be selected at all. With a selectionSource, the default until the source answers. Needs authProxy.enabled.")]
    public bool Selection { get; set; }

    /// <summary>
    /// Gets or sets the live source of the operator lock. Omit to use <see cref="Selection"/> alone.
    /// </summary>
    [Description("An operator console, such as Cratis Direct, that opens and closes the operator lock without a deployment. Its answer wins over selection. Omit to use selection alone.")]
    public RehearsalSelectionSourceSpec? SelectionSource { get; set; }

    /// <summary>
    /// Gets or sets whether the application allows rehearsal switching.
    /// </summary>
    [Description("Whether the application allows rehearsal switching. Its rehearsal declarations still decide who may select which rehearsal.")]
    public bool Switching { get; set; }
}
