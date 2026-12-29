// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using Cratis.Showrunner.StageManager.Performances;
using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// <see cref="IProductionCluster"/> over the Kubernetes API.
/// </summary>
/// <param name="client">The Kubernetes client.</param>
/// <param name="resources">The cluster resources shared with the Performance reconciliation, for reading Secrets and applying resources the same way.</param>
public class ProductionCluster(IKubernetesClient client, IClusterResources resources) : IProductionCluster
{
    /// <summary>
    /// A Vault node is inside the cluster, so no proxy and no redirect. A short timeout, so a silent node does not hold up the reconciliation.
    /// </summary>
    static readonly HttpClient _vaultClient = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(2) };

    /// <inheritdoc/>
    public Task<string?> GetSecretValueAsync(string @namespace, string name, string key, CancellationToken cancellationToken) =>
        resources.GetSecretValueAsync(@namespace, name, key, cancellationToken);

    /// <inheritdoc/>
    public async Task<IReadOnlyDictionary<string, byte[]>?> GetSecretDataAsync(string @namespace, string name, CancellationToken cancellationToken)
    {
        try
        {
            var secret = await client.ApiClient.CoreV1.ReadNamespacedSecretAsync(name, @namespace, cancellationToken: cancellationToken);
            return secret.Data is { } data ? new Dictionary<string, byte[]>(data, StringComparer.Ordinal) : new Dictionary<string, byte[]>(StringComparer.Ordinal);
        }
        catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (HttpOperationException exception)
        {
            throw SecretRequestFailed("read", @namespace, name, exception.Response?.StatusCode);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw SecretRequestFailed("read", @namespace, name, null);
        }
    }

    /// <inheritdoc/>
    public async Task<bool> TryCreateSecretAsync(V1Secret secret, CancellationToken cancellationToken)
    {
        try
        {
            await client.CreateAsync(secret, cancellationToken);
            return true;
        }
        catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.Conflict)
        {
            return false;
        }
        catch (HttpOperationException exception)
        {
            // Do not propagate the Kubernetes request or response body: either may include Secret data.
            throw SecretRequestFailed("create", secret.Metadata.NamespaceProperty, secret.Metadata.Name, exception.Response?.StatusCode);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw SecretRequestFailed("create", secret.Metadata.NamespaceProperty, secret.Metadata.Name, null);
        }
    }

    /// <inheritdoc/>
    public async Task<bool> SecretExistsAsync(string @namespace, string name, CancellationToken cancellationToken) =>
        await client.GetAsync<V1Secret>(name, @namespace, cancellationToken) is not null;

    /// <inheritdoc/>
    public async Task<bool?> GetVaultInitializedAsync(Uri vault, CancellationToken cancellationToken)
    {
        try
        {
            // The seal status needs no token and is answered in every state.
            using var response = await _vaultClient.GetAsync(new Uri(vault, "v1/sys/seal-status"), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("initialized", out var initialized) &&
                initialized.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? initialized.GetBoolean()
                    : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> HasDefinitionAsync(string name, CancellationToken cancellationToken) =>
        await client.GetAsync<V1CustomResourceDefinition>(name, cancellationToken: cancellationToken) is not null;

    /// <inheritdoc/>
    public Task ApplyAsync<TResource>(TResource desired, CancellationToken cancellationToken)
        where TResource : IKubernetesObject<V1ObjectMeta> =>
        resources.ApplyAsync(desired, cancellationToken);

    /// <inheritdoc/>
    public async Task<string?> GetMongoDBStateAsync(string @namespace, string name, CancellationToken cancellationToken) =>
        ManagedMongoDB.StateOf(await client.GetAsync<PerconaServerMongoDB>(name, @namespace, cancellationToken));

    /// <inheritdoc/>
    public Task<V1StatefulSet?> GetStatefulSetAsync(string @namespace, string name, CancellationToken cancellationToken) =>
        client.GetAsync<V1StatefulSet>(name, @namespace, cancellationToken);

    /// <inheritdoc/>
    public async Task<DeploymentReadiness?> GetStatefulSetReadinessAsync(string @namespace, string name, CancellationToken cancellationToken)
    {
        var statefulSet = await client.GetAsync<V1StatefulSet>(name, @namespace, cancellationToken);
        return statefulSet is null
            ? null
            : new(
                statefulSet.Spec.Replicas ?? 1,
                statefulSet.Status?.ReadyReplicas ?? 0,
                statefulSet.Status?.UpdatedReplicas ?? 0,
                statefulSet.Status?.Replicas ?? 0,
                (statefulSet.Status?.ObservedGeneration ?? 0) >= (statefulSet.Metadata.Generation ?? 0));
    }

    /// <inheritdoc/>
    public async Task<bool> StatefulSetUsesSecretAsync(string @namespace, string name, string secretName, CancellationToken cancellationToken)
    {
        try
        {
            var statefulSet = await client.ApiClient.AppsV1.ReadNamespacedStatefulSetAsync(name, @namespace, cancellationToken: cancellationToken);
            return statefulSet.Spec.Template.Spec.Volumes?.Any(volume => volume.Secret?.SecretName == secretName) == true;
        }
        catch (HttpOperationException exception) when (exception.Response?.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public async Task UpdateStatusAsync(Production production, CancellationToken cancellationToken) =>
        await client.UpdateStatusAsync(production, cancellationToken);

    static HttpRequestException SecretRequestFailed(string operation, string @namespace, string name, HttpStatusCode? status) =>
        new($"The Kubernetes API failed to {operation} Secret '{@namespace}/{name}' (HTTP {status?.ToString() ?? "unknown"}).", inner: null, statusCode: status);
}
