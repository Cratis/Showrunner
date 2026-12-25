// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances;
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.Reporting;
using Cratis.Showrunner.Watchdog.Report;
using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.Watchdogs.given;

public class a_publisher : Specification
{
    protected static readonly DateTimeOffset _now = new(2026, 12, 15, 21, 0, 0, TimeSpan.Zero);

    protected WatchdogSettings _settings = default!;
    protected IClusterResources _resources = default!;
    protected RecordingOutboxes _outboxes = default!;
    protected WatchdogPublisher _publisher = default!;
    protected string? _report;
    protected string? _published = WatchdogPublished.Announced.ToJson();
    protected List<V1ConfigMap> _applied = [];

    void Establish()
    {
        _settings = WatchdogSettings.From(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Watchdog:Enabled"] = "true",
                ["Watchdog:Name"] = "kelda",
                ["Watchdog:Production"] = "keldakraft/chronicle",
                ["Watchdog:EventStore"] = "keldakraft",
                ["Watchdog:OperatorAudience"] = "direct"
            }).Build(),
            "showrunner");

        _resources = Substitute.For<IClusterResources>();
        _resources.GetConfigMapValueAsync("showrunner", _settings.StateConfigMap, WatchdogReport.Key, Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult(_report));
        _resources.GetConfigMapValueAsync("showrunner", _settings.PublishedConfigMap, WatchdogPublished.Key, Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult(_published));
        _resources.GetProductionOperatorConnectionSecretNameAsync("keldakraft", "chronicle", Arg.Any<CancellationToken>()).Returns("chronicle-operator");
        _resources.GetSecretValueAsync("keldakraft", "chronicle-operator", Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("chronicle://operator");
        _resources.GetSecretValueAsync("keldakraft", "chronicle-chronicle-tls", ProductionCertificates.CertificateAuthorityKey, Arg.Any<CancellationToken>()).Returns("fixture-ca");
        _resources.When(resources => resources.ApplyAsync(Arg.Any<V1ConfigMap>(), Arg.Any<CancellationToken>())).Do(call => _applied.Add(call.Arg<V1ConfigMap>()));

        _outboxes = new RecordingOutboxes();
        _publisher = new WatchdogPublisher(_resources, _outboxes, new FixedClock(_now));
    }

    public class RecordingOutboxes : IUnderstudyOutboxes
    {
        public List<(string EventStore, string Namespace)> Opened { get; } = [];

        public List<(string Source, object Payload, string Key, string Audience)> Appended { get; } = [];

        public Task<IUnderstudyOutbox> OpenAsync(string connectionString, string eventStore, string @namespace, CancellationToken cancellationToken)
        {
            Opened.Add((eventStore, @namespace));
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

    sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
#endif
