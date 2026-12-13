// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Pulumi;

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// A live source of the operator lock that AuthProxy polls.
/// </summary>
public sealed class RehearsalSelectionSourceArgs
{
    /// <summary>
    /// Gets the absolute https URL AuthProxy polls.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// Gets the existing Secret holding the credential AuthProxy sends as a bearer token, its key defaulting to <c>credential</c>. Give this or <see cref="CredentialValue"/>.
    /// </summary>
    public SecretReferenceArgs? Credential { get; init; }

    /// <summary>
    /// Gets the credential as a value, kept as a Pulumi secret: the component writes the Secret the operator reads. Give this or <see cref="Credential"/>.
    /// </summary>
    public Input<string>? CredentialValue { get; init; }

    /// <summary>
    /// Builds the spec of the source.
    /// </summary>
    /// <param name="context">The context of the Performance.</param>
    /// <returns>The spec.</returns>
    /// <exception cref="ArgumentException">Thrown when the credential is given neither way or both ways.</exception>
    internal Dictionary<string, object> ToSpec(PerformanceContext context)
    {
        if ((Credential is null) == (CredentialValue is null))
        {
            throw new ArgumentException("Give the rehearsal selection source its Credential or its CredentialValue, one of them.");
        }

        return SpecExtensions.NewSpec()
            .Put("url", Url)
            .Put("credential", Credential is null ? DeclareCredential(context) : SpecExtensions.SecretReference(Credential.Name, Credential.Key));
    }

    Dictionary<string, object> DeclareCredential(PerformanceContext context)
    {
        var secretName = $"{context.KubernetesName}-rehearsal-selection";
        context.Declared.Add(StageManagerSecrets.Create(
            context.Parent,
            context.Provider,
            $"{context.Name}-rehearsal-selection",
            secretName,
            context.Namespace,
            context.Labels,
            [new("credential", CredentialValue!)],
            context.DependsOn));
        return SpecExtensions.SecretReference(secretName, null);
    }
}
