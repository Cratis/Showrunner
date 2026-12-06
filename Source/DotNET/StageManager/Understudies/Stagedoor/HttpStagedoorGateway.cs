// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Http.Headers;
using System.Text;
using Cratis.DependencyInjection;
using Cratis.Json;
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.Stagedoor.Signing;
using Cratis.Showrunner.StageManager.Understudies.Reporting;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Makes the requests over HTTPS, each signed with the identity of the Understudy. The address is the one the identity was enrolled with.
/// </summary>
/// <param name="time">The time provider.</param>
[Singleton]
public class HttpStagedoorGateway(TimeProvider time) : IStagedoorGateway
{
    /// <summary>The path facts are sent to.</summary>
    public const string FactsPath = "/stagedoor/facts";

    /// <summary>The path requests are read from.</summary>
    public const string RequestsPath = "/stagedoor/requests";

    /// <summary>The path the recovery certificate is read from.</summary>
    public const string RecoveryCertificatePath = "/stagedoor/recovery-certificate";

    /// <summary>The path files are sent to, followed by the request.</summary>
    public const string UploadsPath = "/stagedoor/uploads/";

    /// <summary>The header carrying the size of an uploaded file.</summary>
    public const string ChecksumHeader = "X-Content-SHA256";

    static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) { Converters = { new ConceptAsJsonConverterFactory() } };
    static readonly HttpClient _client = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    /// <inheritdoc/>
    public async Task SendFactAsync(StoredIdentity identity, UnderstudyFact fact, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new { id = fact.Id, type = fact.Type, payload = fact.Payload }, _options);
        using var request = Signed(identity, HttpMethod.Post, FactsPath, body);
        request.Content = new ByteArrayContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await _client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<StagedoorRequest>> ReadRequestsAsync(StoredIdentity identity, CancellationToken cancellationToken)
    {
        using var request = Signed(identity, HttpMethod.Get, RequestsPath, []);
        using var response = await _client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var answer = await JsonSerializer.DeserializeAsync<RequestsAnswer>(stream, _options, cancellationToken);
        return answer?.Requests ?? [];
    }

    /// <inheritdoc/>
    public async Task<string?> ReadRecoveryCertificateAsync(StoredIdentity identity, CancellationToken cancellationToken)
    {
        using var request = Signed(identity, HttpMethod.Get, RecoveryCertificatePath, []);
        using var response = await _client.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task UploadAsync(StoredIdentity identity, string requestId, Stream content, long length, string sha256, CancellationToken cancellationToken)
    {
        // The signature covers the checksum the file is declared to have; Direct checks the bytes it receives against it, so a file is never held to be signed.
        var path = UploadsPath + Uri.EscapeDataString(requestId);
        using var request = Signed(identity, HttpMethod.Put, path, Encoding.UTF8.GetBytes(sha256));
        request.Content = new StreamContent(content);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentLength = length;
        request.Headers.Add(ChecksumHeader, sha256);
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc/>
    public async Task RefuseAsync(StoredIdentity identity, string requestId, CancellationToken cancellationToken)
    {
        using var request = Signed(identity, HttpMethod.Post, RequestsPath + "/" + Uri.EscapeDataString(requestId) + "/refused", []);
        using var response = await _client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    HttpRequestMessage Signed(StoredIdentity identity, HttpMethod method, string path, byte[] signedBody)
    {
        var endpoint = new Uri(identity.Endpoint);
        if (endpoint.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Stagedoor is only reached over HTTPS.");
        }

        var request = new HttpRequestMessage(method, new Uri(endpoint, path));
        var signed = SignedRequest.Sign(identity.Certificate, method.Method, path, signedBody, time.GetUtcNow());
        request.Headers.Add(SignedRequest.CertificateHeader, signed.Certificate);
        request.Headers.Add(SignedRequest.TimestampHeader, signed.Timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture));
        request.Headers.Add(SignedRequest.NonceHeader, signed.Nonce);
        request.Headers.Add(SignedRequest.SignatureHeader, signed.Signature);
        return request;
    }

    /// <summary>
    /// The answer to a read of the requests.
    /// </summary>
    /// <param name="Requests">The requests.</param>
    sealed record RequestsAnswer(List<StagedoorRequest> Requests);
}
