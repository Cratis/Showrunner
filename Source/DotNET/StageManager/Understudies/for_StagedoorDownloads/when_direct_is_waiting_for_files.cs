// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.Stagedoor.Client;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.StageManager.Understudies.Stagedoor;

namespace Cratis.Showrunner.StageManager.Understudies.for_StagedoorDownloads;

public class when_direct_is_waiting_for_files : an_understudy_reconciliation
{
    const string File = "Events.archive.gz";
    IStagedoorIdentities _identities;
    IStagedoorGateway _gateway;
    string _backupId;
    byte[] _uploaded;
    string _uploadedTo;
    string _checksum;
    List<string> _refused;
    int _sent;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Reporting = new() { Stagedoor = new() { Endpoint = "https://direct.example" } };
        return spec;
    }

    async Task Because()
    {
        var reporter = new UnderstudyReporter([_sink], new UnderstudyMetrics());
        var reconciler = new UnderstudyReconciler(_cluster, _storages, reporter, new UnderstudyOptions("image"), _time, Substitute.For<ILogger<UnderstudyReconciler>>());
        var service = new StagedoorDownloads(reconciler, _identities, _gateway, _storages, reporter, _time, Substitute.For<ILogger<StagedoorDownloads>>());
        _gateway.ReadRequestsAsync(Arg.Any<StoredIdentity>(), Arg.Any<CancellationToken>()).Returns(
            [new StagedoorRequest("one", _backupId, File), new StagedoorRequest("two", _backupId, "not-in-the-backup.gz"), new StagedoorRequest("three", "somebody/else/backup", File)]);
        _sent = await service.ServeAsync(_understudy, CancellationToken.None);
    }

    void Establish()
    {
        _cluster.AddSecret(UnderstudySamples.Production(false).Status.ConnectionSecretName, "connectionString", "chronicle://secret");
        var content = new byte[] { 1, 2, 3, 4 };
        var takenAt = _now.AddHours(-1);
        var prefix = BackupLayout.RunPrefix(_understudy.Spec.ProductionRef, "Studio", "acme", takenAt);
        var manifest = new BackupManifest(BackupManifest.CurrentSchemaVersion, _understudy.Spec.ProductionRef, "Studio", "acme", takenAt, "1.0.0", new RetentionPolicy(), [new(BackupType.Events, "Studio+es+acme", File, content.Length, "abc123")]);
        Data.Seed(prefix + File, content, takenAt);
        Data.Seed(BackupLayout.ManifestKey(prefix), manifest.ToJson(), takenAt);
        _backupId = UnderstudyReporter.BackupIdOf(new CatalogEntry(manifest, BackupLayout.ManifestKey(prefix), new(true, [])));

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var certificate = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _identities = Substitute.For<IStagedoorIdentities>();
        _identities.GetAsync(_understudy, Arg.Any<CancellationToken>()).Returns(new StoredIdentity(certificate, [], "https://direct.example", "stage-manager"));
        _refused = [];
        _gateway = Substitute.For<IStagedoorGateway>();
        _gateway.RefuseAsync(Arg.Any<StoredIdentity>(), Arg.Do<string>(id => _refused.Add(id)), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _gateway.UploadAsync(Arg.Any<StoredIdentity>(), Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<long>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            using var copy = new MemoryStream();
            call.Arg<Stream>().CopyTo(copy);
            _uploaded = copy.ToArray();
            _uploadedTo = call.ArgAt<string>(1);
            _checksum = call.ArgAt<string>(4);
            return Task.CompletedTask;
        });
    }

    [Fact] void should_send_the_one_file_the_manifest_lists() => _sent.ShouldEqual(1);
    [Fact] void should_send_it_as_it_is_stored() => _uploaded.ShouldEqual(new byte[] { 1, 2, 3, 4 });
    [Fact] void should_send_it_to_the_request_it_answers() => _uploadedTo.ShouldEqual("one");
    [Fact] void should_send_the_checksum_of_the_manifest() => _checksum.ShouldEqual("abc123");
    [Fact] void should_refuse_a_file_the_backup_does_not_list() => _refused.ShouldContain("two");
    [Fact] void should_refuse_a_backup_of_somebody_else() => _refused.ShouldContain("three");
    [Fact] void should_report_that_it_was_downloaded() => _sink.Facts.Count(fact => fact.Type == "BackupDownloaded").ShouldEqual(1);
}
#endif
