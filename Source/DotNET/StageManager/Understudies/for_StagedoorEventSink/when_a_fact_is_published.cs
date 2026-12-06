// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Stagedoor;

namespace Cratis.Showrunner.StageManager.Understudies.for_StagedoorEventSink;

public class when_a_fact_is_published : Specification
{
    IStagedoorIdentities _identities;
    IStagedoorGateway _gateway;
    StagedoorEventSink _sink;
    Understudy _stagedoor;
    Understudy _chronicle;
    UnderstudyFact _fact;
    Exception _notEnrolled;

    void Establish()
    {
        _identities = Substitute.For<IStagedoorIdentities>();
        _gateway = Substitute.For<IStagedoorGateway>();
        _sink = new(_identities, _gateway);
        _fact = new("BackupFailed:x", "BackupFailed", new { }, true);
        _stagedoor = new() { Metadata = new() { Name = "backups", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _stagedoor.Spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example" } };
        _chronicle = new() { Metadata = new() { Name = "other", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        _chronicle.Spec.Reporting = new() { EventStore = "Studio" };
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var certificate = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _identities.GetAsync(_stagedoor, Arg.Any<CancellationToken>()).Returns(new StoredIdentity(certificate, [], "https://direct.example", "stage-manager"));
    }

    async Task Because()
    {
        await _sink.PublishAsync(_stagedoor, _fact, CancellationToken.None);
        await _sink.PublishAsync(_chronicle, _fact, CancellationToken.None);
        _identities.GetAsync(_stagedoor, Arg.Any<CancellationToken>()).Returns((StoredIdentity?)null);
        _notEnrolled = await Catch.Exception(() => _sink.PublishAsync(_stagedoor, _fact, CancellationToken.None));
    }

    [Fact] void should_send_it_to_direct_once() => _gateway.Received(1).SendFactAsync(Arg.Any<StoredIdentity>(), _fact, Arg.Any<CancellationToken>());
    [Fact] void should_leave_an_understudy_that_does_not_report_this_way_alone() => _identities.DidNotReceive().GetAsync(_chronicle, Arg.Any<CancellationToken>());
    [Fact] void should_throw_when_not_enrolled_so_the_reporter_tries_again() => _notEnrolled.ShouldBeOfExactType<InvalidOperationException>();
}
#endif
