// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Showrunner.Operations.Channels;
using Cratis.Showrunner.Operations.Checks;
using Cratis.Showrunner.Operations.Link;
using Cratis.Showrunner.Operations.Pipeline;
using Cratis.Showrunner.Operations.Probe;

namespace Cratis.Showrunner.Operations.Configuration;

/// <summary>
/// Reads <see cref="WatchdogSettings"/> from environment variables. The names the Python watchdog used are kept
/// (<c>DISCORD_WEBHOOK_URL</c>, <c>SMTP_SERVER</c>, <c>ALERT_TO</c>, <c>WATCHDOG_HEARTBEAT_URL</c>, <c>PUBLIC_URLS</c>, …) so a
/// deployment moves over without renaming; <c>DIRECT_ALERTS_URL</c>, <c>DIRECT_ALERTS_TOKEN</c> and
/// <c>DIRECT_ALERTS_SOURCE</c> are new. The reference configuration of every variable is in the Operations documentation.
/// </summary>
public static class WatchdogSettingsReader
{
    static readonly string[] _defaultChecks = [PodsCheck.CheckName, NodesCheck.CheckName, VolumesCheck.CheckName];

    static readonly string[] _knownChecks =
    [
        PodsCheck.CheckName,
        NodesCheck.CheckName,
        NodeResourcesCheck.CheckName,
        VolumesCheck.CheckName,
        CertificatesCheck.CheckName,
        CronJobFreshnessCheck.CheckName,
        PbmBackupsCheck.CheckName,
        RestoreDrillCheck.CheckName,
        ReadinessCheck.CheckName,
        PublicUrlsCheck.CheckName,
        OperationalMetricsCheck.CheckName,
        TelemetryBudgetCheck.CheckName,
        ChronicleObserversCheck.CheckName,
        ActionsScheduleAuditCheck.CheckName,
        RunnerPoolCheck.CheckName,
        AgentHarnessCheck.CheckName,
        VolumeSweepCheck.CheckName,
        ProbeCheck.CheckName
    ];

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <param name="environment">The environment variables.</param>
    /// <param name="defaultNamespace">The namespace the watchdog runs in, when <c>WATCHDOG_NAMESPACE</c> is not set.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="WatchdogConfigurationException">The environment does not describe a usable watchdog.</exception>
    public static WatchdogSettings FromEnvironment(IReadOnlyDictionary<string, string> environment, string defaultNamespace)
    {
        var problems = new List<string>();
        string? Get(string name) => environment.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        Uri? GetUrl(string name) => Url(Get(name), name, problems);
        TimeSpan Duration(string name, TimeSpan fallback) => Get(name) is { } text ? DurationOrProblem(text, name, fallback, problems) : fallback;

        var @namespace = Get("WATCHDOG_NAMESPACE") ?? defaultNamespace;
        var options = new WatchdogOptions
        {
            Namespace = @namespace,
            Deployment = Get("WATCHDOG_DEPLOYMENT"),
            RealertInterval = Duration("REALERT_SECONDS", TimeSpan.FromHours(6)),
            EscalateAfter = Duration("ESCALATE_AFTER_SECONDS", TimeSpan.FromHours(24)),
            ScheduleInterval = ScheduleInterval(Get("WATCHDOG_SCHEDULE")),
            WatchdogCronJob = Get("WATCHDOG_CRONJOB"),
            WatchdogJobName = Get("WATCHDOG_JOB_NAME"),
            Deadline = Duration("DEADLINE_SECONDS", TimeSpan.FromSeconds(240))
        };

        var cronJobs = CronJobs(Get("WATCHDOG_CRONJOBS"), @namespace, problems);
        var readiness = Readiness(Get);
        var urls = (Get("PUBLIC_URLS") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(url => Url(url, "PUBLIC_URLS", problems))
            .OfType<Uri>()
            .ToList();
        var pbm = Get("PBM_NAMESPACE") is { } pbmNamespace ? new PbmSettings(pbmNamespace, Duration("PBM_MAX_AGE", TimeSpan.FromHours(3))) : null;
        var drill = Get("RESTORE_DRILL_NAMESPACE") is { } drillNamespace
            ? new RestoreDrillSettings(drillNamespace, Get("RESTORE_DRILL_CRONJOB") ?? "restore-drill", Duration("RESTORE_DRILL_STALE", TimeSpan.FromHours(30)))
            : null;

        var settings = new WatchdogSettings
        {
            Options = options,
            StateConfigMap = Get("WATCHDOG_STATE_CONFIGMAP") ?? "cluster-health-watchdog-state",
            DiscordWebhook = GetUrl("DISCORD_WEBHOOK_URL"),
            Smtp = Smtp(Get, problems),
            Direct = Direct(Get, GetUrl("DIRECT_ALERTS_URL"), problems),
            Link = Link(Get, GetUrl("DIRECT_LINK_URL"), problems),
            Heartbeat = GetUrl("WATCHDOG_HEARTBEAT_URL"),
            Volumes = new VolumesCheckOptions
            {
                ThresholdPercent = int.TryParse(Get("VOLUME_THRESHOLD_PERCENT"), CultureInfo.InvariantCulture, out var threshold) ? threshold : 85,
                Advice = Get("VOLUME_ADVICE") ?? new VolumesCheckOptions().Advice
            },
            NodeResources = new NodeResourcesCheckOptions
            {
                DiskWarningPercent = int.TryParse(Get("NODE_DISK_WARNING_PERCENT"), CultureInfo.InvariantCulture, out var diskWarning) ? diskWarning : 80,
                DiskCriticalPercent = int.TryParse(Get("NODE_DISK_CRITICAL_PERCENT"), CultureInfo.InvariantCulture, out var diskCritical) ? diskCritical : 90,
                CpuRequestsWarningPercent = int.TryParse(Get("NODE_CPU_REQUESTS_WARNING_PERCENT"), CultureInfo.InvariantCulture, out var cpuRequests) ? cpuRequests : 90
            },
            CronJobs = cronJobs,
            Pbm = pbm,
            RestoreDrill = drill,
            Readiness = readiness,
            PublicUrls = urls,
            Prometheus = GetUrl("PROMETHEUS_URL"),
            Metrics = new OperationalMetricsOptions
            {
                PlatformNamespace = Get("PLATFORM_NAMESPACE") ?? new OperationalMetricsOptions().PlatformNamespace,
                Advice = Get("VOLUME_ADVICE") ?? new OperationalMetricsOptions().Advice
            },
            Chronicle = Chronicle(Get, GetUrl("CHRONICLE_URL"), problems),
            Runners = Runners(Get, problems),
            VolumeSweeper = VolumeSweeper(Get, problems),
            Probe = Probe(Get, GetUrl("PROBE_PING_URL"), problems),
            AgentHarness = Get("AGENT_NAMESPACE") is { } agentNamespace
                ? new AgentHarnessOptions
                {
                    Namespace = agentNamespace,
                    CleanupEnabled = string.Equals(Get("CLEANUP_ENABLED"), "true", StringComparison.Ordinal)
                }
                : null,
            GitHubAuditToken = Get("GITHUB_AUDIT_TOKEN"),
            ActionsAudit = new ActionsAuditOptions { Organization = Get("GITHUB_AUDIT_ORG") ?? new ActionsAuditOptions().Organization },
            TelemetryBudget = new TelemetryBudgetOptions
            {
                PlatformNamespace = Get("PLATFORM_NAMESPACE") ?? new TelemetryBudgetOptions().PlatformNamespace,
                SeriesThreshold = int.TryParse(Get("PROMETHEUS_SERIES_THRESHOLD"), CultureInfo.InvariantCulture, out var series) ? series : new TelemetryBudgetOptions().SeriesThreshold
            }
        };

        var enabled = EnabledChecks(Get("WATCHDOG_CHECKS"), settings, problems);
        RequireConfigurationOfEnabledChecks(enabled, settings, problems);
        if (problems.Count > 0)
        {
            throw new WatchdogConfigurationException(problems);
        }

        return settings with { EnabledChecks = enabled };
    }

    static List<string> EnabledChecks(string? explicitList, WatchdogSettings settings, List<string> problems)
    {
        if (explicitList is not null)
        {
            var names = explicitList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            problems.AddRange(names.Where(name => !_knownChecks.Contains(name)).Select(name => $"WATCHDOG_CHECKS names an unknown check '{name}' (known: {string.Join(", ", _knownChecks)})"));
            return [.. names.Where(_knownChecks.Contains).Distinct()];
        }

        // Without a list, the checks that need nothing but the Kubernetes API run, plus every check that has been configured.
        var enabled = new List<string>(_defaultChecks);
        if (settings.CronJobs.Count > 0)
        {
            enabled.Add(CronJobFreshnessCheck.CheckName);
        }

        if (settings.Pbm is not null)
        {
            enabled.Add(PbmBackupsCheck.CheckName);
        }

        if (settings.RestoreDrill is not null)
        {
            enabled.Add(RestoreDrillCheck.CheckName);
        }

        if (settings.Readiness is not null)
        {
            enabled.Add(ReadinessCheck.CheckName);
        }

        if (settings.PublicUrls.Count > 0)
        {
            enabled.Add(PublicUrlsCheck.CheckName);
        }

        if (settings.Prometheus is not null)
        {
            enabled.Add(OperationalMetricsCheck.CheckName);
        }

        if (settings.Chronicle is not null)
        {
            enabled.Add(ChronicleObserversCheck.CheckName);
        }

        if (settings.GitHubAuditToken is not null)
        {
            enabled.Add(ActionsScheduleAuditCheck.CheckName);
        }

        if (settings.Runners is not null)
        {
            enabled.Add(RunnerPoolCheck.CheckName);
        }

        if (settings.AgentHarness is not null)
        {
            enabled.Add(AgentHarnessCheck.CheckName);
        }

        if (settings.VolumeSweeper is not null)
        {
            enabled.Add(VolumeSweepCheck.CheckName);
        }

        if (settings.Probe is not null)
        {
            enabled.Add(ProbeCheck.CheckName);
        }

        if (settings.Prometheus is not null)
        {
            enabled.Add(TelemetryBudgetCheck.CheckName);
        }

        return enabled;
    }

    static void RequireConfigurationOfEnabledChecks(List<string> enabled, WatchdogSettings settings, List<string> problems)
    {
        void Require(string check, bool configured, string variable)
        {
            if (enabled.Contains(check) && !configured)
            {
                problems.Add($"the '{check}' check is enabled but {variable} is not set");
            }
        }

        Require(CronJobFreshnessCheck.CheckName, settings.CronJobs.Count > 0, "WATCHDOG_CRONJOBS");
        Require(PbmBackupsCheck.CheckName, settings.Pbm is not null, "PBM_NAMESPACE");
        Require(RestoreDrillCheck.CheckName, settings.RestoreDrill is not null, "RESTORE_DRILL_NAMESPACE");
        Require(ReadinessCheck.CheckName, settings.Readiness is not null, "READINESS_NAMESPACE");
        Require(PublicUrlsCheck.CheckName, settings.PublicUrls.Count > 0, "PUBLIC_URLS");
        Require(OperationalMetricsCheck.CheckName, settings.Prometheus is not null, "PROMETHEUS_URL");
        Require(TelemetryBudgetCheck.CheckName, settings.Prometheus is not null, "PROMETHEUS_URL");
        Require(ChronicleObserversCheck.CheckName, settings.Chronicle is not null, "CHRONICLE_URL");
        Require(ActionsScheduleAuditCheck.CheckName, settings.GitHubAuditToken is not null, "GITHUB_AUDIT_TOKEN");
        Require(RunnerPoolCheck.CheckName, settings.Runners is not null, "RUNNER_NAMESPACE");
        Require(AgentHarnessCheck.CheckName, settings.AgentHarness is not null, "AGENT_NAMESPACE");
        Require(VolumeSweepCheck.CheckName, settings.VolumeSweeper is not null, "UPCLOUD_USERNAME");
        Require(ProbeCheck.CheckName, settings.Probe is not null, "PROBE_TARGETS");
    }

    static TimeSpan? ScheduleInterval(string? schedule)
    {
        // Only the interval form "*/N * * * *" says how often the watchdog should run; any other schedule skips missed-run detection.
        var minutes = schedule?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return minutes?.StartsWith("*/", StringComparison.Ordinal) == true && int.TryParse(minutes[2..], CultureInfo.InvariantCulture, out var every) && every > 0
            ? TimeSpan.FromMinutes(every)
            : null;
    }

    static List<CronJobExpectation> CronJobs(string? text, string defaultNamespace, List<string> problems)
    {
        var expectations = new List<CronJobExpectation>();
        foreach (var entry in (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // [namespace/]name=maxAge[?]  -  a trailing ? says a missing CronJob is fine.
            var optional = entry.EndsWith('?');
            var parts = entry.TrimEnd('?').Split('=', 2);
            if (parts.Length != 2 || !DurationText.TryParse(parts[1], out var maximumAge))
            {
                problems.Add($"WATCHDOG_CRONJOBS entry '{entry}' is not [namespace/]name=duration, for example db-backups=3h");
                continue;
            }

            var qualified = parts[0].Split('/', 2);
            expectations.Add(qualified.Length == 2
                ? new CronJobExpectation(qualified[0], qualified[1], maximumAge, optional)
                : new CronJobExpectation(defaultNamespace, qualified[0], maximumAge, optional));
        }

        return expectations;
    }

    static ReadinessCheckOptions? Readiness(Func<string, string?> get)
    {
        // CORE_NAMESPACE is the Python watchdog's variable for the one workload it probed.
        var @namespace = get("READINESS_NAMESPACE") ?? get("CORE_NAMESPACE");
        if (@namespace is null)
        {
            return null;
        }

        var defaults = new ReadinessCheckOptions { Namespace = @namespace, LabelSelector = "app=core" };
        return new ReadinessCheckOptions
        {
            Namespace = @namespace,
            LabelSelector = get("READINESS_SELECTOR") ?? defaults.LabelSelector,
            ContainerName = get("READINESS_CONTAINER") ?? (get("CORE_NAMESPACE") is not null ? "core" : null),
            Port = int.TryParse(get("READINESS_PORT"), CultureInfo.InvariantCulture, out var port) ? port : defaults.Port,
            Path = get("READINESS_PATH") ?? defaults.Path,
            HangAdvice = get("READINESS_HANG_ADVICE") ?? defaults.HangAdvice
        };
    }

    static SmtpOptions? Smtp(Func<string, string?> get, List<string> problems)
    {
        string[] variables = ["SMTP_SERVER", "SMTP_PORT", "SMTP_USERNAME", "SMTP_PASSWORD", "ALERT_FROM_NAME", "ALERT_FROM", "ALERT_TO"];
        if (get("SMTP_SERVER") is not { } server)
        {
            return null;
        }

        var missing = variables.Where(name => get(name) is null).ToList();
        if (missing.Count > 0)
        {
            problems.Add($"email is configured (SMTP_SERVER) but {string.Join(", ", missing)} is not set");
            return null;
        }

        if (!int.TryParse(get("SMTP_PORT"), CultureInfo.InvariantCulture, out var port))
        {
            problems.Add("SMTP_PORT is not a number");
            return null;
        }

        return new SmtpOptions(server, port, get("SMTP_USERNAME")!, get("SMTP_PASSWORD")!, get("ALERT_FROM_NAME")!, get("ALERT_FROM")!, get("ALERT_TO")!);
    }

    static ProbeSettings? Probe(Func<string, string?> get, Uri? pingUrl, List<string> problems)
    {
        if (get("PROBE_TARGETS") is not { } json)
        {
            return null;
        }

        try
        {
            var targets = ProbeEvaluator.Override(ProbeTargets.Parse(json), ProbeTargets.ParseOverrides(get("PROBE_BASE_URLS")));
            var gap = int.TryParse(get("PROBE_ROUND_GAP_SECONDS"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds >= 0
                ? TimeSpan.FromSeconds(seconds)
                : ProbeEvaluator.MaximumRoundGap;
            if (gap > ProbeEvaluator.MaximumRoundGap)
            {
                problems.Add($"PROBE_ROUND_GAP_SECONDS may be at most {(int)ProbeEvaluator.MaximumRoundGap.TotalSeconds}");
                return null;
            }

            return new ProbeSettings(targets, gap, pingUrl, get("PROBE_ISSUES_REPOSITORY"), get("PROBE_ISSUES_TOKEN"));
        }
        catch (InvalidOperationException error)
        {
            // The message names what is wrong with the document, never a value from it.
            problems.Add(error.Message);
            return null;
        }
    }

    static VolumeSweeperSettings? VolumeSweeper(Func<string, string?> get, List<string> problems)
    {
        var username = get("UPCLOUD_USERNAME");
        var password = get("UPCLOUD_PASSWORD");
        if (username is null && password is null)
        {
            return null;
        }

        if (username is null || password is null)
        {
            problems.Add("the volume sweeper needs both UPCLOUD_USERNAME and UPCLOUD_PASSWORD");
            return null;
        }

        var defaults = new VolumeSweepOptions();
        var options = defaults with
        {
            MinimumAge = int.TryParse(get("MIN_AGE_SECONDS"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var age) && age >= 0 ? TimeSpan.FromSeconds(age) : defaults.MinimumAge,
            MaximumPerRun = int.TryParse(get("MAX_PER_RUN"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var most) && most >= 0 ? most : defaults.MaximumPerRun,
            DryRun = string.Equals(get("DRY_RUN"), "true", StringComparison.OrdinalIgnoreCase)
        };
        return new VolumeSweeperSettings(username, password, options);
    }

    static RunnerPoolOptions? Runners(Func<string, string?> get, List<string> problems)
    {
        if (get("RUNNER_NAMESPACE") is not { } runnerNamespace)
        {
            return null;
        }

        var scaleSets = (get("RUNNER_SCALE_SETS") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (scaleSets.Length == 0)
        {
            problems.Add("RUNNER_NAMESPACE needs RUNNER_SCALE_SETS, the comma separated scale sets to watch");
            return null;
        }

        var defaults = new RunnerPoolOptions { Namespace = runnerNamespace, ScaleSets = scaleSets };
        return defaults with
        {
            MaximumJobTime = Minutes(get("MAX_JOB_MINUTES"), defaults.MaximumJobTime),
            PendingTime = Minutes(get("PENDING_MINUTES"), defaults.PendingTime),
            StateConfigMap = get("RUNNER_STATE_CONFIGMAP") ?? defaults.StateConfigMap
        };
    }

    static TimeSpan Minutes(string? text, TimeSpan fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes) && minutes >= 0 ? TimeSpan.FromMinutes(minutes) : fallback;

    static ChronicleSettings? Chronicle(Func<string, string?> get, Uri? url, List<string> problems)
    {
        if (url is null)
        {
            return null;
        }

        var clientId = get("CHRONICLE_CLIENT_ID");
        var clientSecret = get("CHRONICLE_CLIENT_SECRET");
        if (clientId is null || clientSecret is null)
        {
            problems.Add("Chronicle needs CHRONICLE_CLIENT_ID and CHRONICLE_CLIENT_SECRET together with CHRONICLE_URL");
            return null;
        }

        return new ChronicleSettings(url, clientId, clientSecret, get("CHRONICLE_CA_CERTIFICATE"));
    }

    static DirectAlertsOptions? Direct(Func<string, string?> get, Uri? url, List<string> problems)
    {
        var token = get("DIRECT_ALERTS_TOKEN");
        if (url is null && token is null)
        {
            return null;
        }

        if (url is null || token is null)
        {
            problems.Add("Cratis Direct needs both DIRECT_ALERTS_URL and DIRECT_ALERTS_TOKEN");
            return null;
        }

        return new DirectAlertsOptions(url, token, get("DIRECT_ALERTS_SOURCE"));
    }

    static DirectLinkOptions? Link(Func<string, string?> get, Uri? url, List<string> problems)
    {
        var instance = get("DIRECT_LINK_INSTANCE");
        if (url is null && instance is null && get("DIRECT_LINK_ENROLLMENT_TOKEN") is null)
        {
            return null;
        }

        if (url is null || instance is null)
        {
            problems.Add("The Direct link needs both DIRECT_LINK_URL and DIRECT_LINK_INSTANCE");
            return null;
        }

        var resource = Guid.Empty;
        if (get("DIRECT_LINK_RESOURCE") is { } text && !Guid.TryParse(text, out resource))
        {
            problems.Add("DIRECT_LINK_RESOURCE is not a GUID");
        }

        var limit = int.TryParse(get("DIRECT_LINK_OUTBOX_LIMIT"), CultureInfo.InvariantCulture, out var parsed) && parsed > 0 ? parsed : new DirectLinkOptions { BaseUrl = url, InstanceName = instance }.OutboxLimit;
        return new DirectLinkOptions
        {
            BaseUrl = url,
            InstanceName = instance,
            EnrollmentToken = get("DIRECT_LINK_ENROLLMENT_TOKEN"),
            Resource = resource,
            StateName = get("DIRECT_LINK_STATE_NAME") ?? new DirectLinkOptions { BaseUrl = url, InstanceName = instance }.StateName,
            Remedies = RemedyBindings(get("DIRECT_LINK_REMEDIES"), problems),
            AllowHttpRemedies = string.Equals(get("DIRECT_LINK_HTTP_REMEDIES"), "true", StringComparison.OrdinalIgnoreCase),
            OutboxLimit = limit,
            RuntimeVersion = typeof(DirectLink).Assembly.GetName().Version?.ToString() ?? "0.0.0"
        };
    }

    /// <summary>
    /// Reads the remedy bindings; each is <c>remedy=namespace/deployment</c>: what Direct's remedy of that name does here.
    /// </summary>
    /// <param name="text">The setting.</param>
    /// <param name="problems">Collects what is wrong.</param>
    /// <returns>The bindings.</returns>
    static List<RemedyBinding> RemedyBindings(string? text, List<string> problems)
    {
        var bindings = new List<RemedyBinding>();
        foreach (var entry in (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split(['=', '/'], StringSplitOptions.TrimEntries);
            if (parts.Length == 3 && parts.All(part => part.Length > 0))
            {
                bindings.Add(new RemedyBinding(parts[0], parts[1], parts[2]));
            }
            else
            {
                problems.Add("DIRECT_LINK_REMEDIES entries must look like remedy=namespace/deployment");
            }
        }

        return bindings;
    }

    static Uri? Url(string? text, string variable, List<string> problems)
    {
        if (text is null)
        {
            return null;
        }

        if (Uri.TryCreate(text, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps))
        {
            return url;
        }

        // The value is not echoed: a webhook URL is a capability.
        problems.Add($"{variable} is not an absolute http(s) URL");
        return null;
    }

    static TimeSpan DurationOrProblem(string text, string variable, TimeSpan fallback, List<string> problems)
    {
        if (DurationText.TryParse(text, out var duration))
        {
            return duration;
        }

        problems.Add($"{variable} is not a duration such as 90s, 30m, 3h or a number of seconds");
        return fallback;
    }
}
