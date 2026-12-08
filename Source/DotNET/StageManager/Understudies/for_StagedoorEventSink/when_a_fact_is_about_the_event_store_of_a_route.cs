// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Stagedoor;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_StagedoorEventSink;

public class when_a_fact_is_about_the_event_store_of_a_route : Specification
{
    IStagedoorIdentities _identities;
    IStagedoorGateway _gateway;
    StagedoorEventSink _sink;
    Understudy _understudy;
    StoredIdentity _default;
    StoredIdentity _studio;

    void Establish()
    {
        _identities = Substitute.For<IStagedoorIdentities>();
        _gateway = Substitute.For<IStagedoorGateway>();
        _sink = new(_identities, _gateway);
        _understudy = new() { Metadata = new() { Name = "backups", NamespaceProperty = "ns" }, Spec = UnderstudySamples.Spec() };
        var studio = new UnderstudyStagedoorRoute { Name = "studio", EnrollmentSecret = "studio-code", EventStores = ["Studio"] };
        _understudy.Spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example", Routes = [studio] } };
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var certificate = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _default = new(certificate, [], "https://direct.example", "stage-manager");
        _studio = new(certificate, [1], "https://direct.example", "stage-manager");
        _identities.GetAsync(_understudy, Arg.Any<CancellationToken>()).Returns(_default);
        _identities.GetAsync(_understudy, studio, Arg.Any<CancellationToken>()).Returns(_studio);
    }

    async Task Because()
    {
        await _sink.PublishAsync(_understudy, new("a", nameof(BackupFilesListed), new BackupFilesListed(new("chronicle"), new("chronicle/Studio/acme/2026-01-01"), []), false), CancellationToken.None);
        await _sink.PublishAsync(_understudy, new("b", nameof(BackupFilesListed), new BackupFilesListed(new("chronicle"), new("chronicle/Direct/acme/2026-01-01"), []), false), CancellationToken.None);
        await _sink.PublishAsync(_understudy, new("c", "BackupFailed", new { }, true), CancellationToken.None);
    }

    [Fact] void should_send_the_fact_of_the_route_through_the_route() => _gateway.Received(1).SendFactAsync(_studio, Arg.Is<UnderstudyFact>(fact => fact.Id == "a"), Arg.Any<CancellationToken>());
    [Fact] void should_send_the_other_stores_and_what_is_about_none_through_the_default() => _gateway.Received(2).SendFactAsync(_default, Arg.Any<UnderstudyFact>(), Arg.Any<CancellationToken>());
}
#endif
