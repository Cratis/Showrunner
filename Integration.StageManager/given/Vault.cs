// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Showrunner.StageManager.Productions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Integration.given;

/// <summary>
/// A fresh in-memory Vault with the policy and token request from the production bootstrap script.
/// </summary>
public sealed class Vault : IAsyncLifetime
{
    internal const string LegacyPath = "secret/data/Synthetic/tenant/keys/1";
    internal const string OtherMountPath = "unrelated/data/Synthetic/tenant/keys/1";
    internal const string PoliciesPath = "sys/policies/acl?list=true";
    internal const string CreateTokenPath = "auth/token/create";
    internal const string Key = "synthetic-key";
    internal const string KeyBody = """{"data":{"key":"synthetic-key"}}""";

    const ushort Port = 8200;
    const string MountBody = """{"type":"kv","options":{"version":"2"}}""";

    IContainer? _container;
    HttpClient? _client;
    string _chronicleToken = string.Empty;

    /// <summary>
    /// Gets the collection fixture for the parameterless specifications.
    /// </summary>
    /// <exception cref="InvalidOperationException">The collection fixture has not been initialized.</exception>
    internal static Vault Current
    {
        get => field ?? throw new InvalidOperationException("The specification must belong to the Vault collection.");
        private set;
    }

    /// <inheritdoc/>
    public async Task InitializeAsync()
    {
        var scheme = TestcontainersSettings.OS.DockerEndpointAuthConfig?.Endpoint.Scheme;
        Assert.True(
            (string.Equals(scheme, "unix", StringComparison.Ordinal) || string.Equals(scheme, "npipe", StringComparison.Ordinal)) &&
            string.IsNullOrEmpty(TestcontainersSettings.DockerHostOverride),
            "The Vault specifications require a local Docker socket without a host override.");

        // Reuse the rendered bootstrap inputs without running its Kubernetes setup or maintaining a second policy.
        var script = BootstrapScripts.Vault.ReplaceLineEndings("\n");
        var policy = Between(script, "read -r -d '' POLICY <<'HCL'\n", "\nHCL");
        var tokenCommand = Between(script, "TOKEN=$(curl", "/v1/auth/token/create\"");
        var tokenBody = Between(tokenCommand, "-d '", "'");
        var root = RandomNumberGenerator.GetHexString(32);
        using var readinessHandler = LocalHttp();

        _container = new ContainerBuilder(ProductionManagedVault.DefaultImage)
            .WithEnvironment("VAULT_DEV_ROOT_TOKEN_ID", root)
            .WithLogger(NullLogger.Instance)
            .WithPortBinding(Port, true)
            .WithCreateParameterModifier(parameters =>
            {
                foreach (var binding in parameters.HostConfig.PortBindings.Values.SelectMany(bindings => bindings))
                {
                    binding.HostIP = IPAddress.Loopback.ToString();
                }
            })

            // Dev mode prints its root token on startup. Do not emit the banner or persist a CLI token.
            .WithEntrypoint("/bin/sh", "-c")
            .WithCommand("exec vault server -dev -dev-no-store-token -dev-listen-address=0.0.0.0:8200 >/dev/null 2>&1")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request
                .ForPort(Port)
                .ForPath("/v1/sys/health")
                .UsingHttpMessageHandler(readinessHandler)))
            .Build();

        using var startup = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await _container.StartAsync(startup.Token);
        _client = new HttpClient(LocalHttp())
        {
            BaseAddress = new Uri($"http://127.0.0.1:{_container.GetMappedPublicPort(Port)}/v1/"),
            Timeout = TimeSpan.FromSeconds(10)
        };

        // Dev mode already mounts KV v2 at secret/. Seed real keys on each side of the mount boundary.
        await SetUp(root, HttpMethod.Post, "sys/mounts/unrelated", Json(MountBody));
        await SetUp(root, HttpMethod.Post, LegacyPath, Json(KeyBody));
        await SetUp(root, HttpMethod.Post, OtherMountPath, Json(KeyBody));
        await SetUp(root, HttpMethod.Put, "sys/policies/acl/chronicle", JsonContent.Create(new { policy }));
        await SetUp(root, HttpMethod.Get, PoliciesPath);

        using var response = await Send(root, HttpMethod.Post, CreateTokenPath, Json(tokenBody));
        RequireSuccess(response, HttpMethod.Post, CreateTokenPath);
        using var issued = await ReadJson(response);
        _chronicleToken = issued.RootElement.GetProperty("auth").GetProperty("client_token").GetString() ?? string.Empty;
        Assert.True(_chronicleToken.Length > 0, "Vault did not issue a Chronicle token.");
        Current = this;
    }

    /// <inheritdoc/>
    public async Task DisposeAsync()
    {
        _chronicleToken = string.Empty;
        _client?.Dispose();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    internal Task<HttpResponseMessage> AsChronicle(HttpMethod method, string path, string? body = null) =>
        Send(_chronicleToken, method, path, body is null ? null : Json(body));

    internal static async Task<JsonDocument> ReadJson(HttpResponseMessage response)
    {
        try
        {
            await using var content = await response.Content.ReadAsStreamAsync();
            return await JsonDocument.ParseAsync(content);
        }
        catch (JsonException)
        {
            // Neither a response body nor its parsing diagnostic belongs in test output.
            throw new InvalidOperationException("Vault returned invalid JSON.");
        }
    }

    static SocketsHttpHandler LocalHttp() => new() { AllowAutoRedirect = false, UseProxy = false };

    static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    static string Between(string script, string opener, string closer)
    {
        var start = script.IndexOf(opener, StringComparison.Ordinal);
        Assert.True(start >= 0, "The Chronicle policy or token request was not found in the bootstrap script.");
        start += opener.Length;
        var end = script.IndexOf(closer, start, StringComparison.Ordinal);
        Assert.True(end > start, "The Chronicle policy or token request was incomplete in the bootstrap script.");
        return script[start..end];
    }

    static void RequireSuccess(HttpResponseMessage response, HttpMethod method, string path) =>
        Assert.True(response.IsSuccessStatusCode, $"Vault setup {method} {path} returned HTTP {(int)response.StatusCode}.");

    async Task SetUp(string root, HttpMethod method, string path, HttpContent? content = null)
    {
        using var response = await Send(root, method, path, content);
        RequireSuccess(response, method, path);
    }

    async Task<HttpResponseMessage> Send(string token, HttpMethod method, string path, HttpContent? content)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("X-Vault-Token", token);
        return await _client!.SendAsync(request);
    }
}
