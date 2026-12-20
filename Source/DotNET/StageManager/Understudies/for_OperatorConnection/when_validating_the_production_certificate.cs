// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Chronicle.Connections;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Productions.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_OperatorConnection;

public class when_validating_the_production_certificate : Specification
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    async Task should_only_accept_a_certificate_issued_by_the_production_authority(bool issuedByProduction, bool expected)
    {
        var now = DateTimeOffset.UtcNow;
        using var productionAuthority = CreateAuthority("Production", now);
        using var foreignAuthority = CreateAuthority("Foreign", now);
        var names = ProductionSamples.Names;
        using var key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={names.ChronicleHost}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var endpoint = request.Create(issuedByProduction ? productionAuthority : foreignAuthority, now.AddHours(-1), now.AddHours(1), [1]);
        var cluster = new FakeUnderstudyCluster();
        cluster.AddSecret(names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, productionAuthority.ExportCertificatePem());
        cluster.AddSecret(names.OperatorClient, ProductionSecretReference.DefaultKey, $"chronicle+srv://showrunner-operator:fixture@{names.ChronicleHost}");
        var understudy = UnderstudySamples.Understudy(UnderstudySamples.Spec());

        using var lease = await OperatorConnection.ReadAsync(understudy, UnderstudySamples.Production(), cluster, CancellationToken.None);
        var connection = new ChronicleConnectionString(lease!.ConnectionString);
        connection.DisableTls.ShouldBeFalse();
        connection.SkipTlsValidation.ShouldBeFalse();
        var authorities = CertificateLoader.LoadCertificateAuthorities(connection.CaCertificatePath!);
        try
        {
            authorities.Cast<X509Certificate2>().Single().Thumbprint.ShouldEqual(productionAuthority.Thumbprint);
            var validate = CertificateLoader.CreateServerCertificateValidationCallback(connection.SkipTlsValidation, pinnedCertificateHash: null, authorities);
            validate(this, endpoint, null, SslPolicyErrors.RemoteCertificateChainErrors).ShouldEqual(expected);
        }
        finally
        {
            foreach (var authority in authorities)
            {
                authority.Dispose();
            }
        }
    }

    [Fact]
    async Task should_not_open_a_production_connection_without_the_authority()
    {
        var cluster = new FakeUnderstudyCluster();
        cluster.AddSecret(ProductionSamples.Names.OperatorClient, ProductionSecretReference.DefaultKey, "chronicle://operator");
        var understudy = UnderstudySamples.Understudy(UnderstudySamples.Spec());

        using var connection = await OperatorConnection.ReadAsync(understudy, UnderstudySamples.Production(), cluster, CancellationToken.None);

        connection.ShouldBeNull();
    }

    static X509Certificate2 CreateAuthority(string name, DateTimeOffset now)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
    }
}
#endif
