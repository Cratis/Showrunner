// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The default <see cref="IControlRoomRegistration"/>: it writes the control room's enrollment code into the Secret the Stage Manager's
/// <c>ControlRoom</c> names, in the namespace this application runs in, using the application's own service account. The operator redeems
/// the code once and removes it. The service account needs to update that one Secret by name and nothing else, which the Stage Manager's
/// Pulumi <c>ControlRoom</c> component grants.
/// </summary>
public sealed class KubernetesControlRoomRegistration : IControlRoomRegistration, IDisposable
{
    const string ServiceAccountDirectory = "/var/run/secrets/kubernetes.io/serviceaccount";

    readonly IOptions<BoxOfficeProductOptions> _options;
    readonly Lazy<HttpClient> _cluster;
    readonly string _serviceAccountDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="KubernetesControlRoomRegistration"/> class for the cluster this application runs in.
    /// </summary>
    /// <param name="options">The <see cref="BoxOfficeProductOptions"/>.</param>
    public KubernetesControlRoomRegistration(IOptions<BoxOfficeProductOptions> options)
        : this(options, null, ServiceAccountDirectory)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="KubernetesControlRoomRegistration"/> class.
    /// </summary>
    /// <param name="options">The <see cref="BoxOfficeProductOptions"/>.</param>
    /// <param name="http">The <see cref="HttpClient"/> to the cluster's API, or null to build the in-cluster one.</param>
    /// <param name="serviceAccountDirectory">The directory the service account's token, namespace and certificate are mounted in.</param>
    internal KubernetesControlRoomRegistration(IOptions<BoxOfficeProductOptions> options, HttpClient? http, string serviceAccountDirectory)
    {
        _options = options;
        _serviceAccountDirectory = serviceAccountDirectory;
        _cluster = new(() => http ?? InCluster(serviceAccountDirectory));
    }

    /// <inheritdoc/>
    public async Task Register(string enrollmentCode, string tunnel, CancellationToken cancellationToken)
    {
        var secret = _options.Value.Direct.ControlRoomEnrollmentSecret;
        if (secret.Length == 0)
        {
            throw new InvalidOperationException("No Secret is named for the control room's enrollment code.");
        }

        var @namespace = (await File.ReadAllTextAsync(Path.Combine(_serviceAccountDirectory, "namespace"), cancellationToken)).Trim();
        var token = (await File.ReadAllTextAsync(Path.Combine(_serviceAccountDirectory, "token"), cancellationToken)).Trim();

        // The address goes beside the code, so the operator redeems the code only at the control plane this product decided to trust.
        var body = new JsonObject { ["stringData"] = new JsonObject { ["code"] = enrollmentCode, ["tunnel"] = tunnel } };
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/namespaces/{Uri.EscapeDataString(@namespace)}/secrets/{Uri.EscapeDataString(secret)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/merge-patch+json");
        using var response = await _cluster.Value.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // What the cluster says is not repeated: it is about a Secret.
            throw new HttpRequestException($"The cluster would not take the enrollment code: HTTP {(int)response.StatusCode}.");
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_cluster.IsValueCreated)
        {
            _cluster.Value.Dispose();
        }
    }

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The handler is owned by the returned client.")]
    static HttpClient InCluster(string directory)
    {
        var host = Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_HOST") ?? throw new InvalidOperationException("This application does not run in a cluster.");
        var port = Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_PORT") ?? "443";
        var authority = X509CertificateLoader.LoadCertificateFromFile(Path.Combine(directory, "ca.crt"));
        var handler = new SocketsHttpHandler
        {
            // A network policy that drops the connection must fail the page quickly, not leave it on "Connecting..." for the default 100 seconds.
            ConnectTimeout = TimeSpan.FromSeconds(5),
            SslOptions = new SslClientAuthenticationOptions
            {
                RemoteCertificateValidationCallback = (_, certificate, chain, errors) =>
                {
                    // The name must be the cluster's own: any other certificate from the same authority, such as a node's, would otherwise be handed
                    // the service account's token and the enrollment code.
                    if (certificate is null || chain is null || errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
                    {
                        return false;
                    }

                    chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                    chain.ChainPolicy.CustomTrustStore.Add(authority);
                    using var leaf = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
                    return chain.Build(leaf);
                },
            },
        };
        return new HttpClient(handler, true) { Timeout = TimeSpan.FromSeconds(15), BaseAddress = new Uri($"https://{(host.Contains(':') ? $"[{host}]" : host)}:{port}") };
    }
}
