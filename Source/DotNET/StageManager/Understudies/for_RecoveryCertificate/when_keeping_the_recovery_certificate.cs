// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Productions.given;
using Cratis.Showrunner.StageManager.Understudies.Downloads;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Recovery;
using k8s.Models;

namespace Cratis.Showrunner.StageManager.Understudies.for_RecoveryCertificate;

public class when_keeping_the_recovery_certificate : Specification
{
    const string Certificate = "-----BEGIN CERTIFICATE-----\nMIIB\n-----END CERTIFICATE-----";

    IUnderstudyInbox _inbox;
    IUnderstudyCluster _cluster;
    RecoveryCertificate _service;
    Understudy _fromOperator;
    Understudy _own;
    int _secretsWrittenAfterTheFirstPass;
    int _secretsWrittenOverall;

    void Establish()
    {
        _inbox = Substitute.For<IUnderstudyInbox>();
        _cluster = Substitute.For<IUnderstudyCluster>();
        _service = new(_cluster, _inbox, Substitute.For<ILogger<RecoveryCertificate>>());
        _fromOperator = new() { Metadata = new() { Name = "backups", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _fromOperator.Spec.Reporting = new() { EventStore = "customers", InboxSequence = "inbox-direct" };
        _fromOperator.Spec.Keys = UnderstudySamples.Keys();
        _fromOperator.Spec.Keys.CertificateFromOperator = true;
        _fromOperator.Spec.Keys.CertificateSecret = new();
        _own = new() { Metadata = new() { Name = "own", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _own.Spec.Keys = UnderstudySamples.Keys();

        var production = UnderstudySamples.Production();
        production.Metadata.NamespaceProperty = "ns";
        _cluster.GetProductionAsync("ns", Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(production);
        _cluster.GetSecretValueAsync("ns", ProductionSamples.Names.OperatorClient, ProductionSecretReference.DefaultKey, Arg.Any<CancellationToken>()).Returns("chronicle://operator");
        _cluster.GetSecretValueAsync("ns", ProductionSamples.Names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, Arg.Any<CancellationToken>()).Returns("fixture-ca");
        _inbox.ReadRecoveryCertificateAsync(Arg.Any<string>(), "customers", "Default", "inbox-direct", Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Certificate);
    }

    async Task Because()
    {
        await _service.EnsureAsync(_fromOperator, CancellationToken.None);
        _secretsWrittenAfterTheFirstPass = _cluster.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IUnderstudyCluster.ApplyAsync));
        _cluster.GetSecretValueAsync("ns", "backups-recovery-certificate", UnderstudyKeys.DefaultCertificateKey, Arg.Any<CancellationToken>()).Returns(Certificate);
        await _service.EnsureAsync(_fromOperator, CancellationToken.None);
        await _service.EnsureAsync(_own, CancellationToken.None);
        _secretsWrittenOverall = _cluster.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IUnderstudyCluster.ApplyAsync));
    }

    [Fact] void should_keep_the_certificate_in_a_secret_of_the_understudys_own() => _cluster.Received(1).ApplyAsync(
        Arg.Is<V1Secret>(secret => secret.Metadata.Name == "backups-recovery-certificate" && secret.StringData[UnderstudyKeys.DefaultCertificateKey].StartsWith("-----BEGIN CERTIFICATE-----")),
        Arg.Any<CancellationToken>());
    [Fact] void should_write_it_once() => _secretsWrittenAfterTheFirstPass.ShouldEqual(1);
    [Fact] void should_not_write_it_again_when_it_is_kept() => _secretsWrittenOverall.ShouldEqual(1);
    [Fact] void should_leave_an_understudy_with_its_own_certificate_alone() => _inbox.ReceivedCalls().Count().ShouldEqual(2);
}
#endif
