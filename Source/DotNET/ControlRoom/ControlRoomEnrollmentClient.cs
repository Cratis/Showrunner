// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Enrolls a control room with the certificate authority an enrollment code names. It speaks the authority's own enrollment protocol over TLS 1.3,
/// trusts only the authority whose fingerprint the code carries, and makes its own key, so the key is never anywhere but the environment.
/// </summary>
/// <remarks>
/// An authority answers a retry of an issuance only for the same key. The key of an attempt is therefore kept in memory until the authority issues or
/// refuses, so a lost answer is recovered by calling the same instance again. A process that restarts before then loses the key.
/// </remarks>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomEnrollmentClient(TimeProvider timeProvider)
{
    const string AuthorityRoute = "/federation/enrollment/authority";
    const string RedeemRoute = "/federation/enrollment/redeem";
    const string RenewRoute = "/federation/enrollment/renew";
    const int MaximumBytes = 64 * 1024;
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

    readonly ConcurrentDictionary<string, byte[]> _pendingKeys = new(StringComparer.Ordinal);
    readonly Func<RemoteCertificateValidationCallback, X509Certificate2?, HttpMessageHandler> _createHandler = CreateHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ControlRoomEnrollmentClient"/> class with a supplied transport factory.
    /// </summary>
    /// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
    /// <param name="createHandler">Creates the HTTP transport for a request.</param>
    internal ControlRoomEnrollmentClient(TimeProvider timeProvider, Func<RemoteCertificateValidationCallback, X509Certificate2?, HttpMessageHandler> createHandler)
        : this(timeProvider) => _createHandler = createHandler;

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

        var attempt = $"redeem:{code.AuthorityFingerprint}:{code.EnrollmentId}";
        using var key = PendingKey(attempt);
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(endpoint, RedeemRoute, authority, null, new { enrollmentId = code.EnrollmentId, secret = code.Secret, csr = Convert.ToBase64String(csr) }, attempt, cancellationToken);
        return issuance is null ? null : Complete(attempt, Credentials(issuance, key, authority, code.AuthorityFingerprint));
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
        var attempt = $"renew:{ControlRoomChain.Fingerprint(authority)}:{certificate.SerialNumber}";
        using var key = PendingKey(attempt);
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(new Uri(current.Endpoint), RenewRoute, authority, certificate, new { csr = Convert.ToBase64String(csr) }, attempt, cancellationToken);
        return issuance is null || issuance.Identity != current.Identity
            ? null
            : Complete(attempt, Credentials(issuance, key, authority, ControlRoomChain.Fingerprint(authority)));
    }

    static SocketsHttpHandler CreateHandler(RemoteCertificateValidationCallback validate, X509Certificate2? client)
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

    ECDsa PendingKey(string attempt)
    {
        var pkcs8 = _pendingKeys.GetOrAdd(attempt, _ =>
        {
            using var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            return created.ExportPkcs8PrivateKey();
        });

        var key = ECDsa.Create();
        key.ImportPkcs8PrivateKey(pkcs8, out _);
        return key;
    }

    ControlRoomCredentials? Complete(string attempt, ControlRoomCredentials? credentials)
    {
        if (credentials is not null)
        {
            _pendingKeys.TryRemove(attempt, out _);
        }

        return credentials;
    }

    async Task<X509Certificate2?> GetAuthority(Uri endpoint, string fingerprint, CancellationToken cancellationToken)
    {
        // One deadline covers the headers and the body.
        using var deadline = new CancellationTokenSource(_timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        try
        {
            // The answer is public data that is accepted only when it matches the fingerprint in the code, so the server is not validated here.
#pragma warning disable CA5359
            using var handler = _createHandler((_, _, _, _) => true, null);
#pragma warning restore CA5359
            using var client = new HttpClient(handler, false) { Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = MaximumBytes };
            using var message = new HttpRequestMessage(HttpMethod.Get, new Uri(endpoint, AuthorityRoute)) { Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionExact };
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            if (!response.IsSuccessStatusCode || await ReadLimited(response.Content, linked.Token) is not { Length: > 0 } bytes)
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

    async Task<Issuance?> Post(Uri endpoint, string route, X509Certificate2 authority, X509Certificate2? client, object request, string attempt, CancellationToken cancellationToken)
    {
        // One deadline covers the headers and the body.
        using var deadline = new CancellationTokenSource(_timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        try
        {
            using var handler = _createHandler(
                (_, certificate, _, errors) => certificate is X509Certificate2 server
                    && !errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)
                    && !errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable)
                    && ControlRoomChain.ChainsTo(server, authority, timeProvider.GetUtcNow(), ControlRoomChain.ServerAuthentication),
                client);
            using var http = new HttpClient(handler, false) { Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = MaximumBytes };
            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(endpoint, route))
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = System.Net.Http.Json.JsonContent.Create(request, options: JsonSerializerOptions.Web)
            };
            using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest)
            {
                // The authority refused, so a retry needs no key.
                _pendingKeys.TryRemove(attempt, out _);
                return null;
            }

            if (response.StatusCode != HttpStatusCode.OK
                || await ReadLimited(response.Content, linked.Token) is not { } bytes)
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
