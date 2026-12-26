// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// What the operator is told about the watchdog it schedules. It is configuration of the operator, not a resource: one watchdog watches what the
/// operator's cluster runs, it is on or off, and it runs at an interval that has a default. In the operator's environment the keys are
/// <c>Watchdog__Enabled</c>, <c>Watchdog__Interval</c> and the others below, which the Helm chart sets from its <c>watchdog</c> values.
/// </summary>
/// <param name="Enabled">Whether the operator schedules the watchdog. Off by default.</param>
/// <param name="Interval">How often the watchdog looks. Whole minutes up to 59 or whole hours up to 23, written such as <c>5m</c> or <c>2h</c>.</param>
/// <param name="Image">The image of the watchdog job.</param>
/// <param name="ResourceName">The name of the CronJob and the base name of the ConfigMaps the job and the operator keep their state in.</param>
/// <param name="Name">The name facts and findings carry, which says which cluster they are about.</param>
/// <param name="Namespace">The namespace the watchdog runs in, which is the operator's own.</param>
/// <param name="ServiceAccount">The service account the job runs as. It holds the read rights the checks need, which the chart grants.</param>
/// <param name="Checks">The checks the job runs, from <see cref="WatchdogSettings.SupportedChecks"/>.</param>
/// <param name="PublicUrls">Public addresses the job calls.</param>
/// <param name="Reporting">Where facts go, or <see langword="null"/> when they are not published.</param>
/// <param name="Problems">What is wrong with the configuration. A watchdog with problems is not scheduled.</param>
public record WatchdogSettings(
    bool Enabled,
    TimeSpan Interval,
    string Image,
    string ResourceName,
    string Name,
    string Namespace,
    string ServiceAccount,
    IReadOnlyList<string> Checks,
    IReadOnlyList<string> PublicUrls,
    WatchdogReporting? Reporting,
    IReadOnlyList<string> Problems)
{
    /// <summary>
    /// The configuration section of the watchdog.
    /// </summary>
    public const string Section = "Watchdog";

    /// <summary>
    /// The image used when the operator's configuration names none.
    /// </summary>
    public const string FallbackImage = "cratis/showrunner-watchdog-job-image:latest";

    /// <summary>
    /// The interval when none is configured.
    /// </summary>
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The checks that are run when none are configured: the ones that need nothing but read rights on the cluster.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultChecks = ["pods", "nodes", "volumes", "certificates"];

    /// <summary>
    /// Every check the operator can schedule. The others of the watchdog that runs on the runtime need settings the operator does not give the job (the
    /// CronJobs to expect, the backup namespace, the readiness address), so a job told to run one would fail on every run; they are refused up front instead.
    /// </summary>
    public static readonly IReadOnlyList<string> SupportedChecks = [.. DefaultChecks, "node-resources", "public-urls"];

    /// <summary>
    /// Gets the name of the ConfigMap the job leaves its state and its report in.
    /// </summary>
    public string StateConfigMap => $"{ResourceName}-state";

    /// <summary>
    /// Gets the name of the ConfigMap the operator remembers what it has published in.
    /// </summary>
    public string PublishedConfigMap => $"{ResourceName}-published";

    /// <summary>
    /// Gets the name of the ConfigMap the operator remembers which systems it has published in.
    /// </summary>
    public string SystemsConfigMap => $"{ResourceName}-systems";

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <param name="configuration">The configuration of the operator.</param>
    /// <param name="podNamespace">The namespace the operator runs in.</param>
    /// <returns>The settings, with the problems found.</returns>
    public static WatchdogSettings From(IConfiguration configuration, string podNamespace)
    {
        var section = configuration.GetSection(Section);
        var problems = new List<string>();

        var interval = DefaultInterval;
        if (section["Interval"] is { Length: > 0 } text && !WatchdogSchedule.TryParse(text, out interval))
        {
            problems.Add($"{Section}:Interval must be whole minutes up to 59 or whole hours up to 23, such as 5m or 2h");
        }

        var production = section["Production"] ?? string.Empty;
        WatchdogReporting? reporting = null;
        if (production.Length > 0)
        {
            var parts = production.Split('/', StringSplitOptions.TrimEntries);
            if (parts is [{ Length: > 0 } productionNamespace, { Length: > 0 } productionName] && section["EventStore"] is { Length: > 0 } eventStore)
            {
                reporting = new WatchdogReporting(productionNamespace, productionName, eventStore, section["Namespace"] is { Length: > 0 } ns ? ns : "Default", section["OperatorAudience"] ?? string.Empty);
            }
            else
            {
                problems.Add($"{Section}:Production must be namespace/name and needs {Section}:EventStore");
            }
        }

        var resourceName = section["ResourceName"] is { Length: > 0 } configured ? configured : "showrunner-watchdog";
        var checks = Split(section["Checks"]);
        foreach (var unsupported in checks.Where(check => !SupportedChecks.Contains(check, StringComparer.Ordinal)))
        {
            problems.Add($"{Section}:Checks names '{unsupported}', which the operator cannot schedule (it can schedule: {string.Join(", ", SupportedChecks)})");
        }

        if (checks.Contains("public-urls", StringComparer.Ordinal) && Split(section["PublicUrls"]).Count == 0)
        {
            problems.Add($"{Section}:Checks names 'public-urls', which needs {Section}:PublicUrls");
        }

        return new WatchdogSettings(
            section.GetValue<bool>("Enabled"),
            interval,
            section["Image"] is { Length: > 0 } image ? image : FallbackImage,
            resourceName,
            section["Name"] is { Length: > 0 } name ? name : podNamespace,
            podNamespace,
            section["ServiceAccount"] is { Length: > 0 } account ? account : resourceName,
            checks.Count > 0 ? checks : DefaultChecks,
            Split(section["PublicUrls"]),
            reporting,
            problems);
    }

    static List<string> Split(string? text) =>
        [.. (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
