// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// What a <see cref="Performance"/> runs and how.
/// </summary>
public class PerformanceSpec
{
    /// <summary>
    /// Gets or sets the Production whose Chronicle the application uses.
    /// </summary>
    [Description("The Production whose Chronicle the application uses. Give this or chronicle.connectionSecretRef.")]
    public ProductionReference? ProductionRef { get; set; }

    /// <summary>
    /// Gets or sets an explicit Chronicle connection, used when no Production is referenced.
    /// </summary>
    [Description("An explicit Chronicle connection. Takes precedence over productionRef.")]
    public ChronicleConnection? Chronicle { get; set; }

    /// <summary>
    /// Gets or sets the application to run.
    /// </summary>
    [Description("The application to run. Not used by a gateway, a Performance whose authProxy names an upstream.")]
    public ApplicationSpec Application { get; set; } = new();

    /// <summary>
    /// Gets or sets the Cratis environment the application runs.
    /// </summary>
    [Description("The Cratis environment the application runs. A gateway needs it only when a provider takes values from it.")]
    public EnvironmentSpec Environment { get; set; } = new();

    /// <summary>
    /// Gets or sets the AuthProxy that fronts the application.
    /// </summary>
    [Description("The AuthProxy that fronts the application.")]
    public AuthProxySpec AuthProxy { get; set; } = new();

    /// <summary>
    /// Gets or sets the onboarding service, one Ante for this application.
    /// </summary>
    [Description("The onboarding service: exactly one Ante for this application.")]
    public OnboardingSpec Onboarding { get; set; } = new();

    /// <summary>
    /// Gets or sets the access control service, one Cratis Identity for this application.
    /// </summary>
    [Description("The access control service: exactly one per-application Cratis Identity for this application. Off unless enabled.")]
    public IdentitySpec Identity { get; set; } = new();

    /// <summary>
    /// Gets or sets how the application is reached from outside the cluster.
    /// </summary>
    [Description("How the application is reached from outside the cluster. AuthProxy is the only public entry point.")]
    public IngressSpec Ingress { get; set; } = new();

    /// <summary>
    /// Gets or sets how the generated signing keys are rotated.
    /// </summary>
    [Description("How the generated signing keys are rotated.")]
    public SigningKeysSpec SigningKeys { get; set; } = new();

    /// <summary>
    /// Gets or sets whether people can select a rehearsal of the application and set availability overrides in it. Setting any of them brings the signed hop from AuthProxy to the application.
    /// </summary>
    [Description("Whether people can select a rehearsal of the application and set availability overrides in it. Closed unless opened here. Setting any of them makes AuthProxy sign forwarded identity to the application over HTTPS on port 8443; without them it reaches the application over plain HTTP on its port.")]
    public RehearsalsSpec Rehearsals { get; set; } = new();

    /// <summary>
    /// Gets or sets how long the Performance runs. Omit to run permanently.
    /// </summary>
    [Description("How long the Performance runs: permanently, or until a given time. Omit to run permanently.")]
    public LifetimeSpec? Lifetime { get; set; }

    /// <summary>
    /// Gets or sets how many versions of the images of this Performance the nodes keep.
    /// </summary>
    [Description("How many versions of this Performance's container images the image retention keeps on every node: the current one and the ones before it. A whole number of 1 or more; anything else is ignored. Omit it to use the cluster's imageRetention.keep, which is 2 (the current and the previous version) unless the chart says otherwise. Only has an effect where the chart's imageRetention is enabled.")]
    public int? ImageRetention { get; set; }
}
