// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Pulumi;
using Pulumi.Kubernetes.Core.V1;
using Pulumi.Kubernetes.Rbac.V1;
using Pulumi.Kubernetes.Types.Inputs.Core.V1;
using Pulumi.Kubernetes.Types.Inputs.Meta.V1;
using Pulumi.Kubernetes.Types.Inputs.Rbac.V1;

namespace Cratis.Showrunner.StageManager.Pulumi.ControlRooms;

/// <summary>
/// Declares a Stage Manager <c>ControlRoom</c>: the way an environment is operated from a control plane such as Cratis Direct, over a
/// tunnel it opens itself. It creates the empty Secret the enrollment code is written to (what is written there later is left alone) and,
/// when the application that receives the code is named, the right for that service account to write that one Secret and nothing else.
/// </summary>
public sealed class ControlRoom : ComponentResource
{
    /// <summary>
    /// The Pulumi type token of the component.
    /// </summary>
    public const string TypeToken = "cratis:showrunner:ControlRoom";

    /// <summary>
    /// The Secret the enrollment code is written to when none is named.
    /// </summary>
    public const string DefaultEnrollmentSecretName = "direct-enrollment";

    static readonly string[] _defaultOperations = ["status", "restart-deployment"];

    /// <summary>
    /// Initializes a new instance of the <see cref="ControlRoom"/> class.
    /// </summary>
    /// <param name="name">The Pulumi name.</param>
    /// <param name="args">The <see cref="ControlRoomArgs"/>.</param>
    /// <param name="options">The optional <see cref="ComponentResourceOptions"/>.</param>
    public ControlRoom(string name, ControlRoomArgs args, ComponentResourceOptions? options = null)
        : base(TypeToken, name, options)
    {
        KubernetesName = args.Name ?? name;
        EnrollmentSecretName = args.EnrollmentSecretName ?? DefaultEnrollmentSecretName;
        var labels = args.Labels.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        var metadata = new ObjectMetaArgs { Name = EnrollmentSecretName, Namespace = args.Namespace };
        foreach (var (label, value) in labels)
        {
            metadata.Labels.Add(label, value);
        }

        var secret = new Secret(
            $"{name}-enrollment",
            new SecretArgs { Metadata = metadata },
            new CustomResourceOptions { Parent = this, Provider = args.Provider, DependsOn = [.. args.DependsOn], IgnoreChanges = { "data", "stringData" } });

        var dependsOn = new List<Resource>([.. args.DependsOn, secret]);
        if (args.EnrollmentWriter is { Length: > 0 } writer)
        {
            var role = new Role(
                $"{name}-enrollment-writer",
                new RoleArgs
                {
                    Metadata = new ObjectMetaArgs { Name = $"{KubernetesName}-enrollment-writer", Namespace = args.Namespace },
                    Rules =
                    {
                        new PolicyRuleArgs
                        {
                            ApiGroups = { string.Empty },
                            Resources = { "secrets" },
                            ResourceNames = { EnrollmentSecretName },
                            Verbs = { "get", "patch", "update" },
                        },
                    },
                },
                new CustomResourceOptions { Parent = this, Provider = args.Provider, DependsOn = [.. args.DependsOn] });
            _ = new RoleBinding(
                $"{name}-enrollment-writer",
                new RoleBindingArgs
                {
                    Metadata = new ObjectMetaArgs { Name = $"{KubernetesName}-enrollment-writer", Namespace = args.Namespace },
                    RoleRef = new RoleRefArgs { ApiGroup = "rbac.authorization.k8s.io", Kind = "Role", Name = $"{KubernetesName}-enrollment-writer" },
                    Subjects = { new SubjectArgs { Kind = "ServiceAccount", Name = writer, Namespace = args.Namespace } },
                },
                new CustomResourceOptions { Parent = this, Provider = args.Provider, DependsOn = [role] });
        }

        var spec = SpecExtensions.NewSpec()
            .Put("endpoint", args.Endpoint)
            .Put("enrollmentSecretName", EnrollmentSecretName)
            .PutList("allowedOperations", args.AllowedOperations.Count > 0 ? args.AllowedOperations : _defaultOperations)
            .PutList("namespaces", args.Namespaces);

        StageManagerCustomResources.Declare(this, args.Provider, name, "ControlRoom", KubernetesName, args.Namespace, labels, spec, dependsOn);
        RegisterOutputs();
    }

    /// <summary>
    /// Gets the Kubernetes name of the control room.
    /// </summary>
    public string KubernetesName { get; }

    /// <summary>
    /// Gets the name of the Secret the enrollment code is written to.
    /// </summary>
    public string EnrollmentSecretName { get; }
}
