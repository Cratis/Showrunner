// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Stagedoor;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Understudies.for_StagedoorRecoveryCertificate;

public class when_keeping_the_recovery_certificate : Specification
{
    const string Certificate = "-----BEGIN CERTIFICATE-----\nMIIB\n-----END CERTIFICATE-----";

    IStagedoorIdentities _identities;
    IStagedoorGateway _gateway;
    IUnderstudyCluster _cluster;
    StagedoorRecoveryCertificate _service;
    Understudy _fromDirect;
    Understudy _own;
    int _secretsWrittenAfterTheFirstPass;
    int _secretsWrittenOverall;

    void Establish()
    {
        _identities = Substitute.For<IStagedoorIdentities>();
        _gateway = Substitute.For<IStagedoorGateway>();
        _cluster = Substitute.For<IUnderstudyCluster>();
        _service = new(_identities, _gateway, _cluster, Substitute.For<ILogger<StagedoorRecoveryCertificate>>());
        _fromDirect = new() { Metadata = new() { Name = "backups", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _fromDirect.Spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example" } };
        _fromDirect.Spec.Keys = UnderstudySamples.Keys();
        _fromDirect.Spec.Keys.CertificateFromStagedoor = true;
        _fromDirect.Spec.Keys.CertificateSecret = new();
        _own = new() { Metadata = new() { Name = "own", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _own.Spec.Keys = UnderstudySamples.Keys();
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var identity = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _identities.GetAsync(_fromDirect, Arg.Any<CancellationToken>()).Returns(new StoredIdentity(identity, [], "https://direct.example", "stage-manager"));
        _gateway.ReadRecoveryCertificateAsync(Arg.Any<StoredIdentity>(), Arg.Any<CancellationToken>()).Returns(Certificate);
    }

    async Task Because()
    {
        await _service.EnsureAsync(_fromDirect, CancellationToken.None);
        _secretsWrittenAfterTheFirstPass = _cluster.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IUnderstudyCluster.ApplyAsync));
        _cluster.GetSecretValueAsync("ns", "backups-recovery-certificate", UnderstudyKeys.DefaultCertificateKey, Arg.Any<CancellationToken>()).Returns(Certificate);
        await _service.EnsureAsync(_fromDirect, CancellationToken.None);
        await _service.EnsureAsync(_own, CancellationToken.None);
        _secretsWrittenOverall = _cluster.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IUnderstudyCluster.ApplyAsync));
    }

    [Fact] void should_keep_the_certificate_in_a_secret_of_the_understudys_own() => _cluster.Received(1).ApplyAsync(
        Arg.Is<V1Secret>(secret => secret.Metadata.Name == "backups-recovery-certificate" && secret.StringData[UnderstudyKeys.DefaultCertificateKey].StartsWith("-----BEGIN CERTIFICATE-----")),
        Arg.Any<CancellationToken>());
    [Fact] void should_write_it_once() => _secretsWrittenAfterTheFirstPass.ShouldEqual(1);
    [Fact] void should_not_write_it_again_when_it_is_kept() => _secretsWrittenOverall.ShouldEqual(1);
    [Fact] void should_leave_an_understudy_with_its_own_certificate_alone() => _identities.DidNotReceive().GetAsync(_own, Arg.Any<CancellationToken>());
}
#endif
