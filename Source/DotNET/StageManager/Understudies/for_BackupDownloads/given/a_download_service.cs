// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Productions.given;
using Cratis.Showrunner.StageManager.Understudies.Catalog;
using Cratis.Showrunner.StageManager.Understudies.Downloads;
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads.given;

/// <summary>
/// An Understudy with one backup in its bucket, a request queue and an uploader that records what it was asked to send where.
/// </summary>
public abstract class a_download_service : an_understudy_reconciliation
{
    protected const string Host = "direct.example";
    protected const string File = "Events.archive.gz";

    protected FakeInbox _inbox;
    protected RecordingUploader _uploader;
    protected int _sent;
    protected string _backupId;
    protected byte[] _content;

    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.Reporting = new() { EventStore = "Studio", InboxSequence = "inbox-direct", TransferHost = Host };
        return spec;
    }

    protected BackupDownloadRequested Request(string? file = null, string? endpoint = null, TimeSpan? validFor = null, string? production = null, string? backup = null) =>
        new(production ?? UnderstudySamples.Name.Replace("-backups", string.Empty, StringComparison.Ordinal), backup ?? _backupId, file ?? File, "transfer-1", endpoint ?? $"https://{Host}/transfers/abc", _now.Add(validFor ?? TimeSpan.FromMinutes(5)));

    protected void Queue(BackupDownloadRequested request, long sequence = 1) => _inbox.Pending.Add(new(sequence, request));

    protected async Task Serve()
    {
        var reconciler = new UnderstudyReconciler(_cluster, _storages, new UnderstudyReporter([_sink], new UnderstudyMetrics()), new UnderstudyOptions("image"), _time, Substitute.For<ILogger<UnderstudyReconciler>>());
        var service = new BackupDownloads(reconciler, _cluster, _inbox, _storages, _uploader, new UnderstudyReporter([_sink], new UnderstudyMetrics()), _time, Substitute.For<ILogger<BackupDownloads>>());
        _sent = await service.ServeAsync(_understudy, CancellationToken.None);
    }

    void Establish()
    {
        _inbox = new();
        _uploader = new();
        _content = [1, 2, 3, 4];
        _cluster.AddSecret(ProductionSamples.Names.OperatorClient, "connectionString", "chronicle://showrunner-operator:fixture@ledger-chronicle");
        _cluster.AddSecret(ProductionSamples.Names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, "fixture-ca");

        var takenAt = _now.AddHours(-1);
        var prefix = BackupLayout.RunPrefix(_understudy.Spec.ProductionRef, "Studio", "acme", takenAt);
        var manifest = new BackupManifest(
            BackupManifest.CurrentSchemaVersion,
            _understudy.Spec.ProductionRef,
            "Studio",
            "acme",
            takenAt,
            "1.0.0",
            new RetentionPolicy(),
            [new(BackupType.Events, "Studio+es+acme", File, _content.Length, "abc123")]);
        Data.Seed(prefix + File, _content, takenAt);
        Data.Seed(BackupLayout.ManifestKey(prefix), manifest.ToJson(), takenAt);
        _backupId = UnderstudyReporter.BackupIdOf(new CatalogEntry(manifest, BackupLayout.ManifestKey(prefix), new(true, [])));
    }

    public class FakeInbox : IUnderstudyInbox
    {
        public List<PendingDownload> Pending { get; } = [];

        public string? Certificate { get; set; }

        public Task<string?> ReadRecoveryCertificateAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, string production, CancellationToken cancellationToken) =>
            Task.FromResult(Certificate);

        public List<string> Connections { get; } = [];

        public Task<IReadOnlyList<PendingDownload>> ReadAsync(string connectionString, string eventStore, string @namespace, string inboxSequence, long after, CancellationToken cancellationToken)
        {
            Connections.Add(connectionString);
            return Task.FromResult<IReadOnlyList<PendingDownload>>([.. Pending.Where(pending => pending.Sequence > after)]);
        }
    }

    public class RecordingUploader : IBackupUploader
    {
        public List<(Uri Address, byte[] Content, string Sha256)> Uploads { get; } = [];

        public Task UploadAsync(Uri address, Stream content, long length, string sha256, CancellationToken cancellationToken)
        {
            using var copy = new MemoryStream();
            content.CopyTo(copy);
            Uploads.Add((address, copy.ToArray(), sha256));
            return Task.CompletedTask;
        }
    }
}
#endif
