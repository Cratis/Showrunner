// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Enrolls a control room with the certificate authority an enrollment code names. It speaks the authority's own enrollment protocol over TLS 1.3,
/// trusts only the authority whose fingerprint the code carries, and makes its own key, so the key is never anywhere but the environment.
/// </summary>
/// <remarks>
/// An authority answers a retry of an issuance only for the same key. The key of an attempt is therefore kept in memory until the authority issues or
/// refuses, so a lost answer is recovered by calling the same instance again within seven days. A process that restarts before then loses the key, and
/// so does an attempt when 256 newer ones are waiting. An older key is overwritten the next time the instance is used.
/// An answer that is not the authority's own, such as one from a proxy, is no answer.
/// </remarks>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
public class ControlRoomEnrollmentClient(TimeProvider timeProvider)
{
    const string AuthorityRoute = "/federation/enrollment/authority";
    const string RedeemRoute = "/federation/enrollment/redeem";
    const string RenewRoute = "/federation/enrollment/renew";
    const int MaximumBytes = 64 * 1024;
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

    readonly ControlRoomPendingKeys _pendingKeys = new();
    readonly Func<RemoteCertificateValidationCallback, X509Certificate2?, HttpMessageHandler> _createHandler = CreateHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ControlRoomEnrollmentClient"/> class with a supplied transport factory.
    /// </summary>
    /// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
    /// <param name="createHandler">Creates the HTTP transport for a request.</param>
    internal ControlRoomEnrollmentClient(TimeProvider timeProvider, Func<RemoteCertificateValidationCallback, X509Certificate2?, HttpMessageHandler> createHandler)
        : this(timeProvider) => _createHandler = createHandler;

    /// <summary>
    /// Gets why the last redemption or renewal returned nothing: what was refused and where, never a secret.
    /// </summary>
    public string LastFailure { get; private set; } = string.Empty;

    /// <summary>
    /// Redeems a code for a certificate.
    /// </summary>
    /// <param name="code">The <see cref="ControlRoomEnrollmentCode"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="ControlRoomCredentials"/>, or null when the authority could not be reached or refused the code.</returns>
    public async Task<ControlRoomCredentials?> Redeem(ControlRoomEnrollmentCode code, CancellationToken cancellationToken)
    {
        LastFailure = string.Empty;
        var endpoint = new Uri(code.Endpoint);
        using var authority = await GetAuthority(endpoint, code.AuthorityFingerprint, cancellationToken);
        if (authority is null)
        {
            return null;
        }

        // The secret is part of the attempt, so a wrong one never costs the key of the right one. Only its hash is kept.
        var attempt = $"redeem:{code.AuthorityFingerprint}:{code.EnrollmentId}:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Secret)))}";
        var (key, pending) = _pendingKeys.Get(attempt, timeProvider.GetUtcNow());
        using var disposing = key;
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(endpoint, RedeemRoute, authority, null, new { enrollmentId = code.EnrollmentId, secret = code.Secret, csr = Convert.ToBase64String(csr) }, () => _pendingKeys.Forget(attempt, pending), cancellationToken);
        if (issuance is null)
        {
            return null;
        }

        var credentials = Credentials(issuance, key, authority, code.AuthorityFingerprint);
        if (credentials is null)
        {
            LastFailure = $"The authority answered, but its certificate was not accepted (outcome {issuance.Outcome}, identity '{issuance.Identity}').";
        }

        return Complete(attempt, pending, credentials);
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
        var (key, pending) = _pendingKeys.Get(attempt, timeProvider.GetUtcNow());
        using var disposing = key;
        var csr = new CertificateRequest("CN=chronicle-federation-peer", key, HashAlgorithmName.SHA256).CreateSigningRequest();
        var issuance = await Post(new Uri(current.Endpoint), RenewRoute, authority, certificate, new { csr = Convert.ToBase64String(csr) }, () => _pendingKeys.Forget(attempt, pending), cancellationToken);
        return issuance is null || issuance.Identity != current.Identity
            ? null
            : Complete(attempt, pending, Credentials(issuance, key, authority, ControlRoomChain.Fingerprint(authority)));
    }

    static string Describe(Exception exception)
    {
        var parts = new List<string>();
        for (var current = exception; current is not null; current = current.InnerException)
        {
            parts.Add(current.GetType().Name + ": " + current.Message);
        }

        return string.Join(" -> ", parts);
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

    static bool Issued(JsonElement outcome) => Is(outcome, 0, "Issued");

    static bool Refused(HttpStatusCode status, JsonElement outcome) =>
        status == HttpStatusCode.Forbidden ? Is(outcome, 1, "Rejected") : Is(outcome, 2, "InvalidRequest");

    /// <summary>
    /// Checks an outcome. Chronicle sends the name of the outcome, the bundled authority its number.
    /// </summary>
    /// <param name="outcome">The outcome that was sent.</param>
    /// <param name="value">The number of the expected outcome.</param>
    /// <param name="name">The name of the expected outcome.</param>
    /// <returns>True when it is the expected outcome.</returns>
    static bool Is(JsonElement outcome, int value, string name) => outcome.ValueKind switch
    {
        JsonValueKind.Number => outcome.TryGetInt32(out var number) && number == value,
        JsonValueKind.String => outcome.GetString() == name,
        _ => false
    };

    static bool Unreachable(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or AuthenticationException or IOException or InvalidOperationException or CryptographicException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    ControlRoomCredentials? Complete(string attempt, object pending, ControlRoomCredentials? credentials)
    {
        if (credentials is not null)
        {
            _pendingKeys.Forget(attempt, pending);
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
                LastFailure = $"The authority's certificate was not served: {(int)response.StatusCode} over HTTP/{response.Version}.";
                return null;
            }

            var authority = X509CertificateLoader.LoadCertificate(bytes);
            if (ControlRoomChain.Fingerprint(authority) == fingerprint)
            {
                return authority;
            }

            authority.Dispose();
            LastFailure = "The authority's certificate is not the one the code names.";
            return null;
        }
        catch (Exception ex) when (Unreachable(ex, cancellationToken))
        {
            LastFailure = $"The authority could not be reached to fetch its certificate: {Describe(ex)}";
            return null;
        }
    }

    async Task<Issuance?> Post(Uri endpoint, string route, X509Certificate2 authority, X509Certificate2? client, object request, Action refused, CancellationToken cancellationToken)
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
            if (response.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest)
                || await ReadLimited(response.Content, linked.Token) is not { } bytes)
            {
                LastFailure = $"The authority answered {(int)response.StatusCode} on {route}, which is not an answer of the authority.";
                return null;
            }

            var issuance = JsonSerializer.Deserialize<Issuance>(bytes, JsonSerializerOptions.Web);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                return issuance;
            }

            LastFailure = $"The authority refused {route}: {(int)response.StatusCode}, outcome {issuance?.Outcome}.";

            // Only the authority's own refusal ends the attempt. Anything else may hide a certificate that was issued, so the key is kept.
            if (issuance is { Certificate: not null, Authority: not null, Identity: not null, Serial: not null, Endpoint: not null } && Refused(response.StatusCode, issuance.Outcome))
            {
                refused();
            }

            return null;
        }
        catch (Exception ex) when (Unreachable(ex, cancellationToken) || ex is JsonException)
        {
            LastFailure = $"The authority could not be asked on {route}: {Describe(ex)}";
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
