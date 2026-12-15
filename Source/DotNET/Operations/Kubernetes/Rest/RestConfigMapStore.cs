// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Showrunner.Operations.State;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest;

/// <summary>
/// An <see cref="IConfigMapStore"/> over <see cref="KubernetesRest"/>, for the ConfigMaps of one namespace.
/// </summary>
/// <param name="api">The API.</param>
/// <param name="namespace">The namespace of the ConfigMaps.</param>
public sealed class RestConfigMapStore(KubernetesRest api, string @namespace) : IConfigMapStore
{
    /// <inheritdoc/>
    public async Task<string?> Read(string configMap, string key, CancellationToken cancellationToken)
    {
        using var map = await api.Get(PathOf(configMap), $"ConfigMap {configMap}", cancellationToken);
        return map is not null
            && map.RootElement.TryGetProperty("data", out var data)
            && data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty(key, out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    /// <inheritdoc/>
    public async Task Write(string configMap, string key, string value, CancellationToken cancellationToken)
    {
        var data = Body(configMap, key, value);
        if (await api.Write(HttpMethod.Patch, PathOf(configMap), data, "application/merge-patch+json", $"ConfigMap {configMap}", cancellationToken))
        {
            return;
        }

        await api.Write(HttpMethod.Post, $"/api/v1/namespaces/{Uri.EscapeDataString(@namespace)}/configmaps", data, "application/json", $"ConfigMap {configMap}", cancellationToken);
    }

    static string Body(string configMap, string key, string value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("apiVersion", "v1");
            writer.WriteString("kind", "ConfigMap");
            writer.WriteStartObject("metadata");
            writer.WriteString("name", configMap);
            writer.WriteEndObject();
            writer.WriteStartObject("data");
            writer.WriteString(key, value);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    string PathOf(string configMap) => $"/api/v1/namespaces/{Uri.EscapeDataString(@namespace)}/configmaps/{Uri.EscapeDataString(configMap)}";
}
