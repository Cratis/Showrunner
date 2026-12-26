// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Pulumi;
using KubernetesProvider = Pulumi.Kubernetes.Provider;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// The inputs of a <see cref="Performance"/>.
/// </summary>
public sealed class PerformanceArgs
{
    /// <summary>
    /// Gets the Kubernetes provider the resources are created with, or null for the default one.
    /// </summary>
    public KubernetesProvider? Provider { get; init; }

    /// <summary>
    /// Gets the Kubernetes name of the Performance, or null to use the Pulumi name of the component.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the namespace of the Performance.
    /// </summary>
    public required Input<string> Namespace { get; init; }

    /// <summary>
    /// Gets the name of the Production whose Chronicle the application uses. Give this or <see cref="ChronicleConnectionSecret"/>.
    /// </summary>
    public Input<string>? ProductionName { get; init; }

    /// <summary>
    /// Gets the namespace of the Production, or null for the namespace of the Performance.
    /// </summary>
    public Input<string>? ProductionNamespace { get; init; }

    /// <summary>
    /// Gets the existing Secret holding an explicit Chronicle connection string, used when no Production is named.
    /// </summary>
    public SecretReferenceArgs? ChronicleConnectionSecret { get; init; }

    /// <summary>
    /// Gets the application to run. Required, except for a gateway: an <see cref="AuthProxy"/> that names an <see cref="AuthProxyArgs.Upstream"/> runs no application.
    /// </summary>
    public ApplicationArgs? Application { get; init; }

    /// <summary>
    /// Gets the Cratis environment the application runs. Required, except for a gateway whose providers all get their credentials as <see cref="AuthProxyProviderArgs.ClientId"/> and <see cref="AuthProxyProviderArgs.ClientSecret"/>.
    /// </summary>
    public PerformanceEnvironmentArgs? Environment { get; init; }

    /// <summary>
    /// Gets the AuthProxy that fronts the application, or null to run none.
    /// </summary>
    public AuthProxyArgs? AuthProxy { get; init; }

    /// <summary>
    /// Gets the onboarding service, one Ante, or null to run none.
    /// </summary>
    public OnboardingArgs? Onboarding { get; init; }

    /// <summary>
    /// Gets the access control service, one per-application Cratis Identity, or null to run none.
    /// </summary>
    public IdentityArgs? Identity { get; init; }

    /// <summary>
    /// Gets how the application is reached from outside the cluster, or null to create no Ingress.
    /// </summary>
    public IngressArgs? Ingress { get; init; }

    /// <summary>
    /// Gets how the generated signing keys are rotated, or null for the operator's default.
    /// </summary>
    public SigningKeysArgs? SigningKeys { get; init; }

    /// <summary>
    /// Gets whether people can select a rehearsal of the application and set availability overrides in it, or null to keep both closed.
    /// Setting any of them also brings the signed hop: AuthProxy signs forwarded identity to the application over HTTPS on port 8443.
    /// Without them, AuthProxy reaches the application over plain HTTP on its port.
    /// </summary>
    public RehearsalsArgs? Rehearsals { get; init; }

    /// <summary>
    /// Gets how long the Performance runs, or null to run permanently.
    /// </summary>
    public LifetimeArgs? Lifetime { get; init; }

    /// <summary>
    /// Gets how many versions of this Performance's container images the image retention of the nodes keeps: the current one and the ones before it. Null uses
    /// the number of the operator, which is 2 unless its chart says otherwise. It has an effect only where the operator's image retention is on.
    /// </summary>
    public int? ImageRetention { get; init; }

    /// <summary>
    /// Gets the labels put on the Performance and on the environment ConfigMap the component writes.
    /// </summary>
    public IDictionary<string, string> Labels { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Gets the resources the Performance and its ConfigMap wait for, such as the namespace and the Production.
    /// </summary>
    public IList<Resource> DependsOn { get; init; } = [];
}
