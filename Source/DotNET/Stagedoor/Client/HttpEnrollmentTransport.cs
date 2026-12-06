// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;
using Cratis.Showrunner.Stagedoor.Authority;

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// Reaches an authority over https: <c>GET /stagedoor/root</c>, <c>POST /stagedoor/redeem</c> and <c>POST /stagedoor/renew</c>. The first two need no
/// credential; the secret is only sent after the root was checked against the code. Renewal presents the current certificate.
/// </summary>
public sealed class HttpEnrollmentTransport : IEnrollmentTransport
{
    /// <summary>
    /// The path of the root.
    /// </summary>
    public const string RootPath = "/stagedoor/root";

    /// <summary>
    /// The path of a redemption.
    /// </summary>
    public const string RedeemPath = "/stagedoor/redeem";

    /// <summary>
    /// The path of a renewal.
    /// </summary>
    public const string RenewPath = "/stagedoor/renew";

    static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    /// <inheritdoc/>
    public async Task<byte[]> GetRoot(string endpoint, CancellationToken cancellationToken)
    {
        using var handler = new HttpClientHandler { CheckCertificateRevocationList = true };
        using var client = new HttpClient(handler, false);
        return await client.GetByteArrayAsync(new Uri(new Uri(endpoint), RootPath), cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IssuedIdentity?> Redeem(string endpoint, Guid enrollmentId, string secret, byte[] publicKey, CancellationToken cancellationToken)
    {
        using var handler = new HttpClientHandler { CheckCertificateRevocationList = true };
        using var client = new HttpClient(handler, false);
        return await Post(client, new Uri(new Uri(endpoint), RedeemPath), new RedeemBody(enrollmentId, secret, Convert.ToBase64String(publicKey)), cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IssuedIdentity?> Renew(string endpoint, X509Certificate2 current, byte[] publicKey, CancellationToken cancellationToken)
    {
        using var handler = new HttpClientHandler { CheckCertificateRevocationList = true };
        handler.ClientCertificates.Add(current);
        using var client = new HttpClient(handler, false);
        return await Post(client, new Uri(new Uri(endpoint), RenewPath), new RenewBody(Convert.ToBase64String(publicKey)), cancellationToken);
    }

    static async Task<IssuedIdentity?> Post<TBody>(HttpClient client, Uri address, TBody body, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(address, content, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var wire = await JsonSerializer.DeserializeAsync<IssuedWire>(stream, _json, cancellationToken);
        return wire is null ? null : new(Convert.FromBase64String(wire.Certificate), Convert.FromBase64String(wire.Root), wire.NotBefore, wire.NotAfter);
    }

    /// <summary>
    /// What a redemption sends.
    /// </summary>
    /// <param name="EnrollmentId">The enrollment.</param>
    /// <param name="Secret">The secret.</param>
    /// <param name="PublicKey">The public key.</param>
    sealed record RedeemBody(Guid EnrollmentId, string Secret, string PublicKey);

    /// <summary>
    /// What a renewal sends.
    /// </summary>
    /// <param name="PublicKey">The public key.</param>
    sealed record RenewBody(string PublicKey);

    /// <summary>
    /// What the authority answers.
    /// </summary>
    /// <param name="Certificate">The certificate.</param>
    /// <param name="Root">The root.</param>
    /// <param name="NotBefore">The start.</param>
    /// <param name="NotAfter">The end.</param>
    sealed record IssuedWire(string Certificate, string Root, DateTimeOffset NotBefore, DateTimeOffset NotAfter);
}
