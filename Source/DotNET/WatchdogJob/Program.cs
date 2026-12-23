// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using System.Runtime.InteropServices;
using Cratis.Showrunner.Operations.Alerts;
using Cratis.Showrunner.Operations.Configuration;
using Cratis.Showrunner.Operations.Kubernetes.Rest;
using Cratis.Showrunner.Operations.Pipeline;
using Cratis.Showrunner.Operations.State;
using Cratis.Showrunner.Watchdog.Report;
using Cratis.Showrunner.WatchdogJob;
using Cratis.Showrunner.WatchdogJob.ImageRetention;

// One pass over the cluster, then the report. The job is configured from the environment the operator gives it, and it never throws: a failed
// pass is a report that says it failed, and a non-zero exit so Kubernetes records the Job as failed too.
using var loggers = LoggerFactory.Create(builder => builder.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
}));
var logger = loggers.CreateLogger("watchdog");

using var cancellation = new CancellationTokenSource();
using var termination = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
{
    context.Cancel = true;
    cancellation.Cancel();
});

// The same image also carries the image retention of a node, which the chart runs as a DaemonSet with this argument.
if (args is [ImageRetentionProgram.Argument, ..])
{
    return await ImageRetentionProgram.Run(logger, cancellation.Token);
}

WatchdogSettings settings;
try
{
    var environment = Environment.GetEnvironmentVariables()
        .Cast<DictionaryEntry>()
        .ToDictionary(entry => (string)entry.Key, entry => entry.Value?.ToString() ?? string.Empty, StringComparer.Ordinal);
    settings = WatchdogSettingsReader.FromEnvironment(environment, CurrentNamespace());
}
catch (WatchdogConfigurationException error)
{
    // The problems name variables, never their values.
    foreach (var problem in error.Problems)
    {
        logger.ConfigurationProblem(problem);
    }

    return 1;
}

var time = TimeProvider.System;
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
KubernetesRest api;
try
{
    api = KubernetesRest.InCluster();
}
catch (InvalidOperationException error)
{
    logger.NotInACluster(error.Message);
    return 1;
}

var reader = new RestClusterReader(api);
var store = new RestConfigMapStore(api, settings.Options.Namespace);
var state = new ConfigMapAlertState(store, settings.StateConfigMap);

var unsupported = new List<string>();
var checks = JobChecks.Create(settings, reader, http, time, unsupported);
foreach (var name in unsupported)
{
    logger.UnsupportedCheck(name);
}

var capture = new FindingsCapture();
var run = new WatchdogRun(
    new FindingCollector(checks, settings.Options, time),
    new WatchdogRunMonitor(reader, settings.Options),
    state,
    new AlertDelivery([new RecordingChannel()], loggers.CreateLogger<AlertDelivery>()),
    null,
    settings.Options,
    time,
    loggers.CreateLogger<WatchdogRun>(),
    capture);

var started = time.GetUtcNow();
var outcome = await run.Run(cancellation.Token);

// The report is written even when the run was cancelled, within a budget of its own.
using var ending = new CancellationTokenSource(TimeSpan.FromSeconds(20));
try
{
    var previous = WatchdogReportJson.Parse(await store.Read(settings.StateConfigMap, WatchdogReport.Key, ending.Token));
    var snapshot = outcome.Succeeded ? await state.Load(ending.Token) : AlertStateSnapshot.Empty;
    var report = ReportBuilder.Build(started, time.GetUtcNow(), outcome.Failure, capture.Findings, snapshot, previous);
    await store.Write(settings.StateConfigMap, WatchdogReport.Key, WatchdogReportJson.Serialize(report), ending.Token);
    logger.Reported(report.Findings.Count, report.Completed);
}
catch (Exception error) when (error is not OperationCanceledException)
{
    // Without a report the operator sees a silent watchdog, which is the right thing to see.
    logger.ReportFailed(error.GetType().Name);
    return 1;
}

return outcome.ExitCode;

static string CurrentNamespace()
{
    const string ServiceAccountNamespace = "/var/run/secrets/kubernetes.io/serviceaccount/namespace";
    return Environment.GetEnvironmentVariable("POD_NAMESPACE")
        ?? (File.Exists(ServiceAccountNamespace) ? File.ReadAllText(ServiceAccountNamespace).Trim() : "default");
}
