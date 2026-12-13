// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// Whether people can select a rehearsal of the application and set availability overrides in it.
/// Setting any of them brings the signed hop with it: Stage Manager generates a forwarded identity key and certificates for the Performance,
/// AuthProxy signs forwarded identity to the application and reaches it over HTTPS on port 8443.
/// </summary>
public sealed class RehearsalsArgs
{
    /// <summary>
    /// Gets whether the operator lock in AuthProxy is open. With a <see cref="SelectionSource"/>, the default until the source answers.
    /// </summary>
    public bool Selection { get; init; }

    /// <summary>
    /// Gets the live source of the operator lock, such as Cratis Direct, or null to use <see cref="Selection"/> alone.
    /// </summary>
    public RehearsalSelectionSourceArgs? SelectionSource { get; init; }

    /// <summary>
    /// Gets whether the application allows rehearsal switching.
    /// </summary>
    public bool Switching { get; init; }

    /// <summary>
    /// Builds the spec of the rehearsals, writing the credential Secret of the source when its credential is given as a value.
    /// </summary>
    /// <param name="context">The context of the Performance.</param>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec(PerformanceContext context) =>
        SpecExtensions.NewSpec()
            .PutWhenTrue("selection", Selection)
            .Put("selectionSource", SelectionSource?.ToSpec(context))
            .PutWhenTrue("switching", Switching);
}
