// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Cratis.Showrunner.Operations.Cluster;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest;

/// <summary>
/// Calls the Kubernetes API over plain HTTP and JSON. It is what a native watchdog reads the cluster with, because the Kubernetes client is
/// not trim and native-compilation safe. It is deliberately small: a bearer token, GET and PATCH or POST with a JSON body.
/// </summary>
/// <param name="http">The HTTP client, with the API server as its base address.</param>
/// <param name="token">Gives the bearer token, read for every call because a service account token is rotated. <see langword="null"/> sends none.</param>
public sealed class KubernetesRest(HttpClient http, Func<string?> token)
{
    /// <summary>
    /// The name of the environment variable that points the client at another API than the cluster's own. It is for development and specifications.
    /// </summary>
    public const string ApiUrlVariable = "WATCHDOG_API_URL";

    const string ServiceAccount = "/var/run/secrets/kubernetes.io/serviceaccount";

    /// <summary>
    /// Creates the client of the pod it runs in: the API server from the environment, trusting the cluster's authority and authenticating with the
    /// pod's service account.
    /// </summary>
    /// <returns>The client.</returns>
    /// <exception cref="InvalidOperationException">The process is not running in a cluster.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The client is the process's one connection to the API and lives as long as the process.")]
    public static KubernetesRest InCluster()
    {
        // For development and for specifications of the job: an address of the API to use instead, over plain HTTP and with no token.
        if (Environment.GetEnvironmentVariable(ApiUrlVariable) is { Length: > 0 } url)
        {
            return new KubernetesRest(new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(20) }, () => null);
        }

        var host = Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_HOST");
        var port = Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_PORT") ?? "443";
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("the watchdog job runs in a cluster: KUBERNETES_SERVICE_HOST is not set");
        }

        var handler = new SocketsHttpHandler();
        var authority = $"{ServiceAccount}/ca.crt";
        if (File.Exists(authority))
        {
            // Trust exactly the cluster's own authority for this client.
            var policy = new X509ChainPolicy { TrustMode = X509ChainTrustMode.CustomRootTrust, RevocationMode = X509RevocationMode.NoCheck };
            policy.CustomTrustStore.Add(X509Certificate2.CreateFromPem(File.ReadAllText(authority)));
            handler.SslOptions.CertificateChainPolicy = policy;
        }

        var address = host.Contains(':', StringComparison.Ordinal) ? $"[{host}]" : host;
        var client = new HttpClient(handler) { BaseAddress = new Uri($"https://{address}:{port}"), Timeout = TimeSpan.FromSeconds(20) };
        return new KubernetesRest(client, () => File.Exists($"{ServiceAccount}/token") ? File.ReadAllText($"{ServiceAccount}/token").Trim() : null);
    }

    /// <summary>
    /// Reads a resource or a list as JSON.
    /// </summary>
    /// <param name="path">The path and query, starting with a slash.</param>
    /// <param name="what">What is read, for the message of a failure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The JSON, which the caller disposes, or <see langword="null"/> when the resource does not exist.</returns>
    /// <exception cref="ClusterReadException">The API answered with another failure or could not be reached.</exception>
    public async Task<JsonDocument?> Get(string path, string what, CancellationToken cancellationToken)
    {
        using var response = await Send(HttpMethod.Get, path, null, what, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reads a resource as text, such as the stats a kubelet serves through the API server.
    /// </summary>
    /// <param name="path">The path and query, starting with a slash.</param>
    /// <param name="what">What is read, for the message of a failure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The text.</returns>
    /// <exception cref="ClusterReadException">The API answered with a failure or could not be reached.</exception>
    public async Task<string> GetText(string path, string what, CancellationToken cancellationToken)
    {
        using var response = await Send(HttpMethod.Get, path, null, what, cancellationToken, allowNotFound: false);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Writes a resource.
    /// </summary>
    /// <param name="method">The method, <c>POST</c> to create or <c>PATCH</c> to change.</param>
    /// <param name="path">The path, starting with a slash.</param>
    /// <param name="body">The JSON body.</param>
    /// <param name="contentType">The content type, such as <c>application/merge-patch+json</c>.</param>
    /// <param name="what">What is written, for the message of a failure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="false"/> when the resource does not exist, so the caller can create it; otherwise <see langword="true"/>.</returns>
    /// <exception cref="ClusterReadException">The API answered with another failure or could not be reached.</exception>
    public async Task<bool> Write(HttpMethod method, string path, string body, string contentType, string what, CancellationToken cancellationToken)
    {
        using var response = await Send(method, path, new StringContent(body, Encoding.UTF8, contentType), what, cancellationToken);
        return response.StatusCode != HttpStatusCode.NotFound;
    }

    async Task<HttpResponseMessage> Send(HttpMethod method, string path, HttpContent? content, string what, CancellationToken cancellationToken, bool allowNotFound = true)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (token() is { Length: > 0 } bearer)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException error)
        {
            // The message of a transport error can carry an address; only the kind of failure is kept.
            throw new ClusterReadException($"could not reach the API to access {what}", null, error);
        }

        if (response.IsSuccessStatusCode || (allowNotFound && response.StatusCode == HttpStatusCode.NotFound))
        {
            return response;
        }

        var status = (int)response.StatusCode;
        response.Dispose();
        throw new ClusterReadException($"could not access {what}: HTTP {status}", status);
    }
}
