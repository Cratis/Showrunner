// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Http.Headers;

namespace Cratis.Showrunner.StageManager.Understudies.Keys;

/// <summary>
/// <see cref="IVaultKeyReader"/> over the HTTP API of Vault, reading a KV version 2 mount.
/// </summary>
public sealed class VaultHttpKeyReader : IVaultKeyReader, IDisposable
{
    /// <summary>
    /// The mount Chronicle keeps its keys under.
    /// </summary>
    public const string DefaultMount = "secret";

    readonly HttpClient _client;
    readonly string _mount;
    readonly VaultCaBundle? _bundle;

    /// <summary>
    /// Initializes a new instance of the <see cref="VaultHttpKeyReader"/> class.
    /// </summary>
    /// <param name="client">The client, whose base address is the Vault address.</param>
    /// <param name="token">The token. It is sent as a header and never logged.</param>
    /// <param name="mount">The KV mount.</param>
    public VaultHttpKeyReader(HttpClient client, string token, string mount = DefaultMount)
        : this(client, token, mount, null)
    {
    }

    VaultHttpKeyReader(HttpClient client, string token, string mount, VaultCaBundle? bundle)
    {
        _client = client;
        _mount = mount;
        _bundle = bundle;
        _client.DefaultRequestHeaders.Add("X-Vault-Token", token);
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<VaultSecret>> ReadTreeAsync(string path, CancellationToken cancellationToken) =>
        ReadTreeAsync(path.Trim('/'), new HashSet<string>(StringComparer.Ordinal), cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<VaultSecret>> ReadMountExceptAsync(IReadOnlySet<string> excludedDirectories, CancellationToken cancellationToken) =>
        ReadTreeAsync(string.Empty, excludedDirectories, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]> TakeSnapshotAsync(CancellationToken cancellationToken)
    {
        using var response = await GetAsync("v1/sys/storage/raft/snapshot", cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public void Dispose() => _client.Dispose();

    /// <summary>
    /// Connects to Vault with system trust and, when supplied, the additional CA bundle.
    /// </summary>
    /// <param name="address">The Vault address.</param>
    /// <param name="token">The token. It is sent as a header and never logged.</param>
    /// <param name="bundle">The additional trust, kept alive by the caller for the lifetime of the reader.</param>
    /// <returns>A reader for the Vault.</returns>
    internal static VaultHttpKeyReader Connect(Uri address, string token, VaultCaBundle? bundle)
    {
        var client = bundle is null ? new HttpClient() : ClientWithBundle(bundle);
        try
        {
            client.BaseAddress = address;
            return new(client, token, DefaultMount, bundle);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    static HttpClient ClientWithBundle(VaultCaBundle bundle)
    {
#pragma warning disable CA2000 // The HttpClient owns the handler and disposes it.
        var handler = new SocketsHttpHandler
        {
            SslOptions = new() { RemoteCertificateValidationCallback = (_, certificate, chain, errors) => bundle.Trusts(certificate, chain, errors) }
        };
#pragma warning restore CA2000
        return new(handler, disposeHandler: true);
    }

    static string EscapePath(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    async Task<HttpResponseMessage> GetAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return await _client.GetAsync(path, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError == HttpRequestError.SecureConnectionError && _client.BaseAddress is { } address)
        {
            throw new VaultNotTrusted(address, _bundle?.Rejection ?? exception.InnerException?.Message ?? exception.Message, exception);
        }
    }

    async Task<IReadOnlyList<VaultSecret>> ReadTreeAsync(string path, IReadOnlySet<string> excludedDirectories, CancellationToken cancellationToken)
    {
        var secrets = new List<VaultSecret>();
        await ReadAsync(path, excludedDirectories, secrets, cancellationToken);
        return secrets;
    }

    async Task ReadAsync(string path, IReadOnlySet<string> excludedDirectories, List<VaultSecret> secrets, CancellationToken cancellationToken)
    {
        if (excludedDirectories.Contains(path))
        {
            return;
        }

        using var listing = await GetAsync($"v1/{EscapePath(_mount)}/metadata/{EscapePath(path)}?list=true", cancellationToken);
        if (listing.StatusCode == HttpStatusCode.NotFound)
        {
            return;
        }

        listing.EnsureSuccessStatusCode();
        using var document = await JsonDocument.ParseAsync(await listing.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var prefix = path.Length == 0 ? string.Empty : $"{path}/";
        var keys = document.RootElement.GetProperty("data").GetProperty("keys").EnumerateArray().Select(element => element.GetString()!);
        if (path.Length == 0)
        {
            // Sweep the current layout last, even if a migration has not created its directory at the time of the root listing.
            const string currentDirectory = VaultKeyPaths.CurrentRoot + "/";
            keys = keys.Where(key => !string.Equals(key, currentDirectory, StringComparison.Ordinal)).Append(currentDirectory);
        }

        foreach (var key in keys)
        {
            if (key.EndsWith('/'))
            {
                await ReadAsync(prefix + key.TrimEnd('/'), excludedDirectories, secrets, cancellationToken);
            }
            else
            {
                await ReadSecretAsync(prefix + key, secrets, cancellationToken);
            }
        }
    }

    async Task ReadSecretAsync(string path, List<VaultSecret> secrets, CancellationToken cancellationToken)
    {
        using var response = await GetAsync($"v1/{EscapePath(_mount)}/data/{EscapePath(path)}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            // KV v2 lists metadata even when the latest version is deleted. Never try an older version.
            return;
        }

        response.EnsureSuccessStatusCode();
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var data = document.RootElement.GetProperty("data").GetProperty("data").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString()! : property.Value.GetRawText(), StringComparer.Ordinal);
        secrets.Add(new() { Path = path, Data = data });
    }
}
