// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Productions.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.StageManager.Understudies.for_ChronicleOutboxEventSink.given;

public class a_sink : Specification
{
    protected FakeUnderstudyCluster _cluster;
    protected RecordingOutboxes _outboxes;
    protected Understudy _understudy;
    protected UnderstudyFact _fact;
    protected ChronicleOutboxEventSink _sink;

    protected virtual UnderstudyReporting? Reporting => new() { EventStore = "Studio", Namespace = "Default", OperatorAudience = "direct" };

    void Establish()
    {
        var spec = UnderstudySamples.Spec();
        spec.Reporting = Reporting;
        _understudy = UnderstudySamples.Understudy(spec);
        _cluster = new() { Production = UnderstudySamples.Production(false) };
        _cluster.AddSecret(ProductionSamples.Names.ChronicleTls, ProductionCertificates.CertificateAuthorityKey, "fixture-ca");
        _outboxes = new();
        _fact = new("UnderstudyBackupTaken:ledger/Studio/_/20260315T110000Z", nameof(UnderstudyBackupTaken), new object(), false);
        _sink = new(_cluster, _outboxes, Substitute.For<ILogger<ChronicleOutboxEventSink>>());
    }

    public class RecordingOutboxes : IUnderstudyOutboxes
    {
        public List<(string Connection, string EventStore, string Namespace)> Opened { get; } = [];

        public List<(string Source, object Payload, string Key, string Audience)> Appended { get; } = [];

        public Task<IUnderstudyOutbox> OpenAsync(string connectionString, string eventStore, string @namespace, CancellationToken cancellationToken)
        {
            Opened.Add((connectionString, eventStore, @namespace));
            return Task.FromResult<IUnderstudyOutbox>(new Outbox(this));
        }

        sealed class Outbox(RecordingOutboxes owner) : IUnderstudyOutbox
        {
            public Task AppendOnceAsync(string eventSourceId, object payload, string idempotencyKey, string audience, CancellationToken cancellationToken)
            {
                owner.Appended.Add((eventSourceId, payload, idempotencyKey, audience));
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
#endif
