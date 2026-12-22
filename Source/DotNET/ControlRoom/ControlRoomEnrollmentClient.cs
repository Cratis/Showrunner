// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Enrolls a control room with the certificate authority an enrollment code names. It speaks the authority's own enrollment protocol over TLS 1.3,
/// trusts only the authority whose fingerprint the code carries, and makes its own key, so the key is never anywhere but the environment.
/// </summary>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomEnrollmentClient(TimeProvider timeProvider)
{
    const string AuthorityRoute = "/federation/enrollment/authority";
    const string RedeemRoute = "/federation/enrollment/redeem";
    const string RenewRoute = "/federation/enrollment/renew";
    const int MaximumBytes = 64 * 1024;
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
    readonly ConcurrentDictionary<string, ECDsa> _pendingKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Redeems a code for a certificate.
    /// </summary>
    /// <param name="code">The <see cref="ControlRoomEnrollmentCode"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomCredentials"/>, or null when the authority could not be reached or refused the code.</returns>
    public async Task<ControlRoomCredentials?> Redeem(ControlRoomEnrollmentCode code, CancellationToken cancellationToken)
    {
        var endpoint = new Uri(code.Endpoint);
        using var authority = await GetAuthority(endpoint, code.AuthorityFingerprint, cancellationToken);
        if (authority is null)
        {
            return null;
        }

        // The key of an attempt is kept until the authority has given a definitive answer. When the answer is lost the authority may already have issued for
        // this key, and a retry with the same key is how it recognizes the request and hands the same certificate out again.
        var key = _pendingKeys.GetOrAdd(code.EnrollmentId, _ => ECDsa.Create(ECCurve.NamedCurves.nistP256));
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(endpoint, RedeemRoute, authority, null, new { enrollmentId = code.EnrollmentId, secret = code.Secret, csr = Convert.ToBase64String(csr) }, cancellationToken);
        if (issuance is null)
        {
            return null;
        }

        _pendingKeys.TryRemove(code.EnrollmentId, out _);
        try
        {
            return Credentials(issuance, key, authority, code.AuthorityFingerprint);
        }
        finally
        {
            key.Dispose();
        }
    }

    /// <summary>
    /// Asks for a new certificate for the same identity, with a new key.
    /// </summary>
    /// <param name="current">The credentials that are about to expire.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The new <see cref="ControlRoomCredentials"/>, or null when the authority could not be reached or refused.</returns>
    public async Task<ControlRoomCredentials?> Renew(ControlRoomCredentials current, CancellationToken cancellationToken)
    {
        using var authority = current.LoadAuthority();
        using var certificate = current.LoadCertificate();
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(new Uri(current.Endpoint), RenewRoute, authority, certificate, new { csr = Convert.ToBase64String(csr) }, cancellationToken);
        return issuance is null || issuance.Identity != current.Identity
            ? null
            : Credentials(issuance, key, authority, ControlRoomChain.Fingerprint(authority));
    }

    static SocketsHttpHandler CreateHandler(System.Net.Security.RemoteCertificateValidationCallback validate, X509Certificate2? client)
    {
        var handler = new SocketsHttpHandler { ConnectTimeout = _timeout, AllowAutoRedirect = false, UseProxy = false };
#pragma warning disable CA5398 // Enrollment accepts TLS 1.3 only, as the authority does.
        handler.SslOptions.EnabledSslProtocols = SslProtocols.Tls13;
#pragma warning restore CA5398
        handler.SslOptions.RemoteCertificateValidationCallback = validate;
        if (client is not null)
        {
            handler.SslOptions.ClientCertificates = [client];
        }

        return handler;
    }

    static async Task<byte[]?> ReadLimited(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > MaximumBytes)
        {
            return null;
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        await using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaximumBytes)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return buffer.ToArray();
    }

    static ControlRoomCredentials? Credentials(Issuance issuance, ECDsa key, X509Certificate2 authority, string authorityFingerprint)
    {
        if (!Issued(issuance.Outcome) || ControlRoomChain.Fingerprint(authority) != authorityFingerprint)
        {
            return null;
        }

        using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(issuance.Certificate));
        using var certificateKey = certificate.GetECDsaPublicKey();
        if (certificateKey?.ExportSubjectPublicKeyInfo().AsSpan().SequenceEqual(key.ExportSubjectPublicKeyInfo()) != true
            || ControlRoomChain.GetIdentity(certificate) != issuance.Identity)
        {
            return null;
        }

        return new(
            certificate.ExportCertificatePem(),
            key.ExportPkcs8PrivateKeyPem(),
            authority.ExportCertificatePem(),
            issuance.Identity,
            certificate.SerialNumber,
            new DateTimeOffset(certificate.NotAfter),
            issuance.Endpoint);
    }

    static bool Issued(JsonElement outcome) =>
        outcome.ValueKind == JsonValueKind.Number ? outcome.TryGetInt32(out var number) && number == 0 : outcome.ValueKind == JsonValueKind.String && outcome.GetString() == "Issued";

    static bool Unreachable(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or AuthenticationException or IOException or InvalidOperationException or CryptographicException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    async Task<X509Certificate2?> GetAuthority(Uri endpoint, string fingerprint, CancellationToken cancellationToken)
    {
        try
        {
            // The answer is public data that is accepted only when it matches the fingerprint in the code, so the server is not validated here.
#pragma warning disable CA5359
            using var handler = CreateHandler((_, _, _, _) => true, null);
#pragma warning restore CA5359
            using var client = new HttpClient(handler, false) { Timeout = _timeout, MaxResponseContentBufferSize = MaximumBytes };
            using var message = new HttpRequestMessage(HttpMethod.Get, new Uri(endpoint, AuthorityRoute)) { Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionExact };
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode || await ReadLimited(response.Content, cancellationToken) is not { Length: > 0 } bytes)
            {
                return null;
            }

            var authority = X509CertificateLoader.LoadCertificate(bytes);
            if (ControlRoomChain.Fingerprint(authority) == fingerprint)
            {
                return authority;
            }

            authority.Dispose();
            return null;
        }
        catch (Exception ex) when (Unreachable(ex, cancellationToken))
        {
            return null;
        }
    }

    async Task<Issuance?> Post(Uri endpoint, string route, X509Certificate2 authority, X509Certificate2? client, object request, CancellationToken cancellationToken)
    {
        try
        {
            using var handler = CreateHandler(
                (_, certificate, _, errors) => certificate is X509Certificate2 server
                    && !errors.HasFlag(System.Net.Security.SslPolicyErrors.RemoteCertificateNameMismatch)
                    && !errors.HasFlag(System.Net.Security.SslPolicyErrors.RemoteCertificateNotAvailable)
                    && ControlRoomChain.ChainsTo(server, authority, timeProvider.GetUtcNow(), ControlRoomChain.ServerAuthentication),
                client);
            using var http = new HttpClient(handler, false) { Timeout = _timeout, MaxResponseContentBufferSize = MaximumBytes };
            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(endpoint, route))
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = System.Net.Http.Json.JsonContent.Create(request, options: JsonSerializerOptions.Web)
            };

            // One deadline covers the headers and the body, so an answer that stalls after its headers does not hold the reconciliation.
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(_timeout);
            using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (response.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest)
                || await ReadLimited(response.Content, deadline.Token) is not { } bytes)
            {
                return null;
            }

            return JsonSerializer.Deserialize<Issuance>(bytes, JsonSerializerOptions.Web);
        }
        catch (Exception ex) when (Unreachable(ex, cancellationToken) || ex is JsonException)
        {
            return null;
        }
    }

    sealed record Issuance(
        JsonElement Outcome,
        string Certificate,
        string Authority,
        string Identity,
        string Serial,
        DateTimeOffset NotAfter,
        string Endpoint);
}
