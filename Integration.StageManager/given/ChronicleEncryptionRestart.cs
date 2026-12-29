// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle.Contracts.EventStores;
using Cratis.Chronicle.Contracts.EventTypes;
using Cratis.Chronicle.Contracts.Observation;
using Cratis.Chronicle.Contracts.Observation.Webhooks;
using Cratis.Chronicle.Contracts.Security;
using Cratis.Chronicle.Contracts.Sequences;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Productions.given;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using DotNet.Testcontainers.Volumes;
using Grpc.Core;
using Grpc.Net.Client;
using k8s.Models;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

namespace Cratis.Showrunner.StageManager.Integration.given;

/// <summary>
/// Runs the Production's Chronicle configuration before and after replacing the TLS keystore, on the same SQLite volume.
/// </summary>
internal static class ChronicleEncryptionRestart
{
    const string Image = "cratis/chronicle:19.148.0";
    const string Store = "encryption-restart";
    const string EventNamespace = "Default";
    const string EventTypeId = "restart-probe";
    const string Webhook = "restart-receiver";
    const string Sequence = "event-log";
    const string TargetHost = "receiver";
    const ushort TargetPort = 8443;
    const ushort ChroniclePort = 35000;
    const string Target = "https://receiver:8443";
    const string Schema = """{"type":"object","properties":{"marker":{"type":"string"}},"required":["marker"]}""";
    const string Prefix = "Cratis__Chronicle__";
    const string ReceiverScript = """
        const https = require('node:https');
        const fs = require('node:fs');
        const { randomUUID } = require('node:crypto');
        const token = randomUUID();
        const delivered = new Set();
        https.createServer({ key: fs.readFileSync('/fixture/key.pem'), cert: fs.readFileSync('/fixture/cert.pem') }, (req, res) => {
            let body = '';
            req.on('data', chunk => body += chunk);
            req.on('end', () => {
                if (req.url === '/.well-known/openid-configuration') {
                    res.setHeader('Content-Type', 'application/json');
                    res.end(JSON.stringify({token_endpoint: 'https://receiver:8443/token'}));
                } else if (req.url === '/token' && req.method === 'POST') {
                    const form = new URLSearchParams(body);
                    if (form.get('grant_type') !== 'client_credentials' || form.get('client_id') !== 'receiver' ||
                        form.get('client_secret') !== process.env.RECEIVER_SECRET) {
                        res.writeHead(401).end();
                        return;
                    }
                    res.setHeader('Content-Type', 'application/json');
                    res.end(JSON.stringify({access_token: token, token_type: 'Bearer', expires_in: 300}));
                } else if (req.url === '/events' && req.headers.authorization === `Bearer ${token}`) {
                    for (const marker of ['before-renewal', 'after-renewal']) {
                        if (body.includes(`"${marker}"`)) delivered.add(marker);
                    }
                    res.writeHead(204).end();
                } else if (req.url.startsWith('/delivered/') && delivered.has(req.url.slice(11))) {
                    res.writeHead(204).end();
                } else {
                    res.writeHead(404).end();
                }
            });
        }).listen(8443);
        """;

    internal static async Task<(bool Delivered, bool MissingCertificate, bool TokenIssued, bool RetiredKeys)> Run(bool upgrade, bool newProduction = false)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var cancellationToken = timeout.Token;
        var receiverSecret = GeneratedSecret.New();
        var tlsPassword = GeneratedSecret.New();
        using var receiverCertificate = Certificate(TargetHost);
        using var tlsBefore = Certificate("localhost");
        using var tlsAfter = Certificate("localhost");
        await using var network = new NetworkBuilder().WithLogger(NullLogger.Instance).Build();
        await using var data = new VolumeBuilder().WithLogger(NullLogger.Instance).Build();
        await network.CreateAsync(cancellationToken);
        await data.CreateAsync(cancellationToken);
        await using var receiver = await StartReceiver(network, receiverCertificate, receiverSecret, cancellationToken);
        using var deliveries = Client(receiverCertificate, receiver, TargetPort);
        var production = ProductionSamples.Production(ProductionSamples.External());
        // The legacy version selects the shared-certificate settings; both containers run the same production image.
        if (!newProduction)
        {
            production.Spec.Version = "16.33.0";
        }
        var cluster = new FakeProductionCluster();
        cluster.SecretValues["apps/ledger-mongo/connectionString"] = "mongodb://unused";
        await PutSecret(cluster, "ledger-chronicle-keystore", new() { ["password"] = Encoding.UTF8.GetBytes(tlsPassword) }, cancellationToken);
        if (newProduction)
        {
            await Reconcile(production, cluster, cancellationToken);
        }

        await SetTls(cluster, tlsBefore, tlsPassword, cancellationToken);
        await Reconcile(production, cluster, cancellationToken);
        await using (var chronicle = await StartChronicle(cluster, network, data, receiverCertificate, tlsBefore, cancellationToken))
        {
            using var client = Client(tlsBefore, chronicle, ChroniclePort);
            var token = await GetToken(client, cluster, cancellationToken);
            Require(token is not null, "Chronicle did not issue the initial client token.");
            await EnsureStoredDataProtectionKey(client, token!, cancellationToken);
            using var grpc = Channel(client);
            var admin = await GetToken(client, cluster, cancellationToken, administrator: true);
            Require(admin is not null, "Chronicle did not issue the initial administrator token.");
            var call = Authenticated(admin!, cancellationToken);
            await RegisterWebhook(grpc, receiverSecret, call);
            await Append(grpc, "before-renewal", call);
            Require(await WaitUntil(async () => await WasDelivered(deliveries, "before-renewal", cancellationToken), cancellationToken), "The original certificate did not deliver the authenticated webhook.");
        }

        if (upgrade)
        {
            production.Spec.Version = ProductionSamples.External().Version;
            // Reconcile while the original keystore is still present, before cert-manager replaces it.
            await Reconcile(production, cluster, cancellationToken);
        }

        await SetTls(cluster, tlsAfter, tlsPassword, cancellationToken);
        await using var restarted = await StartChronicle(cluster, network, data, receiverCertificate, tlsAfter, cancellationToken);
        using var restartedClient = Client(tlsAfter, restarted, ChroniclePort);
        var newToken = await GetToken(restartedClient, cluster, cancellationToken);
        if (newToken is null)
        {
            return (false, false, false, false);
        }

        using var restartedGrpc = Channel(restartedClient);
        var restartedCall = Authenticated(newToken, cancellationToken);
        await Append(restartedGrpc, "after-renewal", restartedCall);
        var delivered = false;
        var missing = false;
        await WaitUntil(async () =>
        {
            delivered = await WasDelivered(deliveries, "after-renewal", cancellationToken);
            missing = await KeystoreMissing(restartedGrpc, restarted, restartedCall, cancellationToken);
            return delivered || missing;
        }, cancellationToken);
        using var report = await CertificateDiagnostics(restartedClient, newToken, cancellationToken);
        var retiredKeys = report.RootElement.GetProperty("retiredCertificatesInUse").GetBoolean();
        return (delivered, missing, true, retiredKeys);
    }

    static async Task Reconcile(Production production, FakeProductionCluster cluster, CancellationToken cancellationToken)
    {
        var reconciler = new ProductionReconciler(cluster, new ProductionPreparation(cluster), TimeProvider.System, NullLogger<ProductionReconciler>.Instance);
        await reconciler.ReconcileAsync(production, cancellationToken);
    }

    static Task SetTls(FakeProductionCluster cluster, X509Certificate2 certificate, string password, CancellationToken cancellationToken) =>
        PutSecret(cluster, "ledger-chronicle-tls", new()
        {
            ["keystore.p12"] = certificate.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, password),
            ["ca.crt"] = Encoding.UTF8.GetBytes(certificate.ExportCertificatePem())
        }, cancellationToken);

    static Task PutSecret(FakeProductionCluster cluster, string name, Dictionary<string, byte[]> values, CancellationToken cancellationToken) =>
        cluster.ApplyAsync(new V1Secret { Metadata = new() { Name = name, NamespaceProperty = "apps" }, Data = values }, cancellationToken);

    static X509Certificate2 Certificate(string host)
    {
        using var key = RSA.Create(3072);
        var request = new CertificateRequest($"CN={host}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(host);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.KeyCertSign, true));
        var now = DateTimeOffset.UtcNow;
        return request.CreateSelfSigned(now.AddDays(-1), now.AddYears(1));
    }

    static async Task<IContainer> StartReceiver(INetwork network, X509Certificate2 certificate, string clientSecret, CancellationToken cancellationToken)
    {
        using var key = certificate.GetRSAPrivateKey()!;
        var privateKey = Encoding.UTF8.GetBytes(key.ExportPkcs8PrivateKeyPem());
        try
        {
            var container = new ContainerBuilder("node:22-alpine")
                .WithLogger(NullLogger.Instance)
                .WithNetwork(network)
                .WithNetworkAliases(TargetHost)
                .WithPortBinding(TargetPort, true)
                .WithEnvironment("RECEIVER_SECRET", clientSecret)
                .WithResourceMapping(privateKey, new FileInfo("/fixture/key.pem"))
                .WithResourceMapping(Encoding.UTF8.GetBytes(certificate.ExportCertificatePem()), new FileInfo("/fixture/cert.pem"))
                .WithResourceMapping(Encoding.UTF8.GetBytes(ReceiverScript), new FileInfo("/fixture/receiver.cjs"))
                .WithCommand("node", "/fixture/receiver.cjs")
                .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(TargetPort))
                .Build();
            return await Start(container, cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(privateKey);
        }
    }

    static Task<IContainer> StartChronicle(FakeProductionCluster cluster, INetwork network, IVolume data, X509Certificate2 receiverCertificate, X509Certificate2 tlsCertificate, CancellationToken cancellationToken)
    {
        var pod = cluster.AppliedNamed<V1StatefulSet>("ledger-chronicle")!.Spec.Template.Spec;
        var workload = pod.Containers.Single();
        var builder = new ContainerBuilder(Image)
            .WithLogger(NullLogger.Instance)
            .WithNetwork(network)
            .WithVolumeMount(data, "/database")
            .WithCreateParameterModifier(parameters => parameters.User = "0")
            .WithPortBinding(ChroniclePort, true)
            .WithResourceMapping(Encoding.UTF8.GetBytes(receiverCertificate.ExportCertificatePem()), new FileInfo("/fixture/trusted-ca.pem"));
        foreach (var environment in workload.Env.Where(IsCertificateOrAuthentication))
        {
            var reference = environment.ValueFrom?.SecretKeyRef;
            var value = reference is null ? environment.Value : cluster.AppliedSecretValue(reference.Name, reference.Key);
            builder = builder.WithEnvironment(environment.Name, value ?? throw new InvalidOperationException("An environment Secret entry was not found."));
        }

        foreach (var mount in workload.VolumeMounts)
        {
            var projection = pod.Volumes.Single(volume => volume.Name == mount.Name).Secret;
            if (projection?.SecretName is not ("ledger-chronicle-tls" or "ledger-chronicle-encryption"))
            {
                continue;
            }

            var secret = cluster.AppliedNamed<V1Secret>(projection.SecretName)!;
            foreach (var file in projection.Items)
            {
                builder = builder.WithResourceMapping(secret.Data[file.Key], new FileInfo($"{mount.MountPath}/{file.Path}"));
            }
        }

        var container = builder
            .WithEnvironment("SSL_CERT_FILE", "/fixture/trusted-ca.pem")
            .WithEnvironment($"{Prefix}Storage__Type", "Sqlite")
            .WithEnvironment($"{Prefix}Storage__ConnectionDetails", "Data Source=/database/chronicle.db")
            .WithEnvironment($"{Prefix}Webhooks__AllowedHosts__0", TargetHost)
            .WithEnvironment($"{Prefix}ExternalServices__AllowedHosts__0", TargetHost)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request
                .UsingTls(true).ForPort(ChroniclePort).ForPath("/health/ready").UsingHttpMessageHandler(Trust(tlsCertificate))))
            .Build();
        return Start(container, cancellationToken);
    }

    static bool IsCertificateOrAuthentication(V1EnvVar variable) =>
        variable.Name.StartsWith($"{Prefix}Tls__", StringComparison.Ordinal) ||
        variable.Name.StartsWith($"{Prefix}EncryptionCertificate__", StringComparison.Ordinal) ||
        variable.Name.StartsWith($"{Prefix}Authentication__", StringComparison.Ordinal) ||
        variable.Name.StartsWith($"{Prefix}Clients__", StringComparison.Ordinal);

    static async Task<IContainer> Start(IContainer container, CancellationToken cancellationToken)
    {
        try
        {
            await container.StartAsync(cancellationToken);
            return container;
        }
        catch
        {
            await container.DisposeAsync();
            // Testcontainers can include raw container output when a start fails; don't forward it.
            throw new InvalidOperationException("An encryption-restart fixture container did not become ready.");
        }
    }

    static HttpClientHandler Trust(X509Certificate2 expected) => new()
    {
        ServerCertificateCustomValidationCallback = (_, presented, _, _) => string.Equals(presented?.Thumbprint, expected.Thumbprint, StringComparison.OrdinalIgnoreCase)
    };

    static HttpClient Client(X509Certificate2 certificate, IContainer container, ushort port) => new(Trust(certificate))
    {
        BaseAddress = new UriBuilder(Uri.UriSchemeHttps, container.Hostname, container.GetMappedPublicPort(port)).Uri
    };

    static GrpcChannel Channel(HttpClient client) => GrpcChannel.ForAddress(client.BaseAddress!, new GrpcChannelOptions { HttpClient = client });

    static CallContext Authenticated(string token, CancellationToken cancellationToken) =>
        new(new CallOptions(new Metadata { { "Authorization", $"Bearer {token}" } }, cancellationToken: cancellationToken));

    static async Task<string?> GetToken(HttpClient client, FakeProductionCluster cluster, CancellationToken cancellationToken, bool administrator = false)
    {
        var credentials = administrator
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["grant_type"] = "password",
                ["username"] = ChronicleCredentials.AdminUserName,
                ["password"] = cluster.AppliedSecretValue("ledger-chronicle-credentials", "adminPassword")!
            }
            : new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = ChronicleCredentials.ApplicationsClientId,
                ["client_secret"] = cluster.AppliedSecretValue("ledger-chronicle-credentials", "clientSecret")!
            };
        using var form = new FormUrlEncodedContent(credentials);
        using var response = await client.PostAsync("/connect/token", form, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return json.RootElement.TryGetProperty("access_token", out var token) && token.GetString() is { Length: > 0 } value ? value : null;
    }

    static async Task RegisterWebhook(GrpcChannel channel, string receiverSecret, CallContext call)
    {
        var store = await channel.CreateGrpcService<IEventStores>().EnsureEventStore(new() { Name = Store }, call);
        Require(store.IsSuccess, "The fixture event store was not registered.");
        var eventTypes = await channel.CreateGrpcService<IEventTypes>().RegisterEventTypes(new()
        {
            EventStore = Store,
            Types = [new() { Type = new() { Id = EventTypeId, Generation = 1 }, Schema = Schema, Generations = [new() { Generation = 1, Schema = Schema }] }]
        }, call);
        Require(eventTypes.IsSuccess, "The fixture event type was not registered.");
        var webhook = await channel.CreateGrpcService<IWebhooks>().AddWebhook(new()
        {
            EventStore = Store,
            Name = Webhook,
            Url = $"{Target}/events",
            EventSequenceId = Sequence,
            EventTypes = [new Cratis.Chronicle.Contracts.Events.EventType { Id = EventTypeId, Generation = 1 }],
            IsActive = true,
            AuthorizationType = AuthorizationType.OAuth,
            OAuthAuthority = Target,
            OAuthClientId = TargetHost,
            OAuthClientSecret = receiverSecret
        }, call);
        Require(webhook.IsSuccess, "The authenticated webhook was not registered.");
    }

    static async Task Append(GrpcChannel channel, string marker, CallContext call)
    {
        var appended = await channel.CreateGrpcService<IEventSequences>().Append(new()
        {
            EventStore = Store,
            Namespace = EventNamespace,
            EventSequenceId = Sequence,
            EventSourceId = marker,
            EventType = new() { Id = EventTypeId, Generation = 1 },
            Content = JsonSerializer.Serialize(new { marker }),
            Occurred = DateTimeOffset.UtcNow
        }, call);
        Require(appended.IsSuccess && appended.Response.IsSuccess, "The probe event was not appended.");
    }

    static async Task<bool> WasDelivered(HttpClient client, string marker, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync($"/delivered/{marker}", cancellationToken);
        return response.IsSuccessStatusCode;
    }

    static async Task<bool> KeystoreMissing(GrpcChannel channel, IContainer container, CallContext call, CancellationToken cancellationToken)
    {
        const string MissingCertificate = "EncryptionCertificateNotInRing";
        var partitions = await channel.CreateGrpcService<IFailedPartitions>().GetFailedPartitions(new() { EventStore = Store, Namespace = EventNamespace, ObserverId = Webhook }, call);
        if (partitions.SelectMany(partition => partition.Attempts).Any(attempt =>
            attempt.StackTrace?.Contains(MissingCertificate, StringComparison.Ordinal) == true || attempt.Messages.Any(MissingCertificateMessage)))
        {
            return true;
        }

        // The subscription can fail before an event reaches the failed-partition path.
        var (stdout, stderr) = await container.GetLogsAsync(ct: cancellationToken);
        return stdout.Contains(MissingCertificate, StringComparison.Ordinal) || stderr.Contains(MissingCertificate, StringComparison.Ordinal) ||
            MissingCertificateMessage(stdout) || MissingCertificateMessage(stderr);
    }

    static bool MissingCertificateMessage(string message) =>
        message.Contains("was protected by the encryption certificate", StringComparison.Ordinal) && message.Contains("is not in the ring", StringComparison.Ordinal);

    static async Task EnsureStoredDataProtectionKey(HttpClient client, string token, CancellationToken cancellationToken)
    {
        // Antiforgery tokens exercise the same persistent Data Protection ring, even when the OAuth token format does not.
        using var request = new HttpRequestMessage(HttpMethod.Get, "/.cratis/antiforgery");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var report = await CertificateDiagnostics(client, token, cancellationToken);
        Require(report.RootElement.GetProperty("dataProtectionKeys").EnumerateArray().Any(), "The fixture did not store a Data Protection key protected by a certificate.");
    }

    static async Task<JsonDocument> CertificateDiagnostics(HttpClient client, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/diagnostics/encryption-certificates");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    static void Require(bool condition, string failure)
    {
        if (!condition)
        {
            throw new InvalidOperationException(failure);
        }
    }

    static async Task<bool> WaitUntil(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(45);
        do
        {
            if (await condition())
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
        while (DateTimeOffset.UtcNow < deadline);
        return false;
    }
}
#endif
