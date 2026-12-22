// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Cratis.Showrunner.StageManager.Understudies.for_VaultHttpKeyReader.given;

sealed class a_vault_over_tls : IDisposable
{
    readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    readonly X509Certificate2 _leaf;
    readonly X509Certificate2 _intermediate;
    readonly X509Certificate2 _root;
    readonly SslStreamCertificateContext _certificateContext;

    public a_vault_over_tls(string hostname = "127.0.0.1", bool serverAuthentication = true, bool sendIntermediate = true)
    {
        var now = DateTimeOffset.UtcNow;
        _root = CreateRoot(now);
        _intermediate = CreateIntermediate(_root, now);
        _leaf = Issue("CN=Vault spec leaf", _intermediate, now, hostname, serverAuthentication);
        _certificateContext = SslStreamCertificateContext.Create(_leaf, sendIntermediate ? [_intermediate, _root] : null, offline: true);
        _listener.Start();
    }

    public Uri Address => new($"https://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");
    public string RootPem => _root.ExportCertificatePem();
    public string IntermediatePem => _intermediate.ExportCertificatePem();

    public static X509Certificate2 CreateRoot(DateTimeOffset now)
    {
        using var key = RSA.Create(2048);
        var request = Request($"CN=Vault spec root {Guid.NewGuid():N}", key);
        MarkAsCa(request);
        return request.CreateSelfSigned(now.AddDays(-2), now.AddDays(2));
    }

    public static X509Certificate2 CreateIntermediate(X509Certificate2 root, DateTimeOffset now) => Issue("CN=Vault spec intermediate", root, now);

    public async Task<int> ServeAsync(CancellationToken cancellationToken)
    {
        using var connection = await _listener.AcceptTcpClientAsync(cancellationToken);
        await using var tls = new SslStream(connection.GetStream());
        var requests = 0;
        try
        {
            await tls.AuthenticateAsServerAsync(new() { ServerCertificateContext = _certificateContext }, cancellationToken);
            using var reader = new StreamReader(tls, Encoding.ASCII, leaveOpen: true);
            while (await reader.ReadLineAsync(cancellationToken) is { } request)
            {
                requests++;
                while (await reader.ReadLineAsync(cancellationToken) is { Length: > 0 })
                {
                    // Read and discard the headers. The presence of a request is enough to test rejection.
                }

                var body = request.Contains("/metadata/", StringComparison.Ordinal)
                    ? """{"data":{"keys":["1"]}}"""
                    : """{"data":{"data":{"key":"one"}}}""";
                await tls.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {body.Length}\r\n\r\n{body}"), cancellationToken);
            }
        }
        catch (Exception exception) when (exception is AuthenticationException or IOException)
        {
            // A rejected handshake can end as an alert or a closed connection. Observe whether it got as far as HTTP.
        }

        return requests;
    }

    public void Dispose()
    {
        _listener.Dispose();
        _leaf.Dispose();
        _intermediate.Dispose();
        _root.Dispose();
    }

    static X509Certificate2 Issue(string subject, X509Certificate2 issuer, DateTimeOffset now, string? hostname = null, bool serverAuthentication = true)
    {
        using var key = RSA.Create(2048);
        var request = Request(subject, key);
        if (hostname is null)
        {
            MarkAsCa(request);
        }
        else
        {
            var names = new SubjectAlternativeNameBuilder();
            if (IPAddress.TryParse(hostname, out var address))
            {
                names.AddIpAddress(address);
            }
            else
            {
                names.AddDnsName(hostname);
            }

            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(serverAuthentication ? "1.3.6.1.5.5.7.3.1" : "1.3.6.1.5.5.7.3.2")], true));
        }

        var notAfter = hostname is null ? now.AddDays(1) : now.AddHours(12);
        using var signed = request.Create(issuer, now.AddDays(-1), notAfter, RandomNumberGenerator.GetBytes(16));
        using var withKey = signed.CopyWithPrivateKey(key);

        // SslStream on macOS needs an identity that can be opened from the imported certificate and key.
        return X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pkcs12), null);
    }

    static CertificateRequest Request(string subject, RSA key) => new(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    static void MarkAsCa(CertificateRequest request)
    {
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
    }
}
#endif
