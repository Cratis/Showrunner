// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Pulumi;
using KubernetesProvider = Pulumi.Kubernetes.Provider;

namespace Cratis.Showrunner.StageManager.Pulumi.ControlRooms;

/// <summary>
/// The arguments of a <see cref="ControlRoom"/>.
/// </summary>
public sealed class ControlRoomArgs
{
    /// <summary>
    /// Gets the Kubernetes provider the resources are created with. The stack's default when null.
    /// </summary>
    public KubernetesProvider? Provider { get; init; }

    /// <summary>
    /// Gets the Kubernetes name of the control room. The Pulumi name when null.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the namespace of the control room, its enrollment Secret and the application it belongs to.
    /// </summary>
    public required Input<string> Namespace { get; init; }

    /// <summary>
    /// Gets the address of the control plane to connect out to. Optional: the enrollment code carries the address of the authority that
    /// issued it, and that is used when this is null.
    /// </summary>
    public string? Endpoint { get; init; }

    /// <summary>
    /// Gets the name of the Secret the enrollment code is written to. <c>direct-enrollment</c> when null, which is where
    /// Showrunner's Cratis Direct connection page writes it.
    /// </summary>
    public string? EnrollmentSecretName { get; init; }

    /// <summary>
    /// Gets the operations the control plane may ask this environment to run. Status and restart of a deployment when empty.
    /// </summary>
    public IList<string> AllowedOperations { get; init; } = [];

    /// <summary>
    /// Gets the namespaces the control plane may report on and restart deployments in. Only the namespace of the control room when empty.
    /// </summary>
    public IList<string> Namespaces { get; init; } = [];

    /// <summary>
    /// Gets the service account, in the namespace of the control room, that is allowed to write the enrollment code: the one the
    /// application runs as. Nothing is granted when null.
    /// </summary>
    public string? EnrollmentWriter { get; init; }

    /// <summary>
    /// Gets the labels to put on what is created.
    /// </summary>
    public IDictionary<string, string> Labels { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Gets the resources everything here waits for, such as the namespace or the operator.
    /// </summary>
    public IList<Resource> DependsOn { get; init; } = [];
}
