// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using System.Diagnostics;
using System.Text.Json;

namespace Cratis.Showrunner.StageManager.Pulumi.Operators.for_StageManagerOperator;

/// <summary>
/// A deployment asks for the watchdog by saying that it wants one and how often it looks. What it says is run through <c>helm template</c> of the chart in this
/// repository, so a value that drifted from the chart is a setting that does not arrive at the operator. It does nothing when helm is not on the PATH.
/// </summary>
public class when_asking_for_the_watchdog : Specification
{
    string _manifest = string.Empty;
    string _without = string.Empty;
    bool _helm;

    async Task Because()
    {
        var chart = FindChart();
        if (chart is null || !await Helm("version", "--short").ContinueWith(task => task.IsCompletedSuccessfully && task.Result.Exit == 0))
        {
            return;
        }

        _helm = true;
        _manifest = await Render(chart, new StageManagerOperatorArgs
        {
            Version = "9.8.7",
            Watchdog = new StageManagerWatchdogArgs
            {
                Interval = "2m",
                Checks = ["pods", "nodes"],
                Reporting = new StageManagerWatchdogReportingArgs { ProductionNamespace = "keldakraft", ProductionName = "chronicle", EventStore = "keldakraft", OperatorAudience = "direct" }
            }
        });
        _without = await Render(chart, new StageManagerOperatorArgs { Version = "9.8.7" });
    }

    [Fact] void should_tell_the_operator_to_schedule_it() => Holds("- name: Watchdog__Enabled\n              value: \"true\"").ShouldBeTrue();
    [Fact] void should_tell_the_operator_how_often() => Holds("- name: Watchdog__Interval\n              value: \"2m\"").ShouldBeTrue();
    [Fact] void should_run_the_job_image_of_the_version() => Holds("cratis/showrunner-watchdog-job-image:9.8.7").ShouldBeTrue();
    [Fact] void should_tell_the_operator_which_checks() => Holds("- name: Watchdog__Checks\n              value: \"pods,nodes\"").ShouldBeTrue();
    [Fact] void should_tell_the_operator_where_to_publish() => Holds("- name: Watchdog__Production\n              value: \"keldakraft/chronicle\"").ShouldBeTrue();
    [Fact] void should_not_grant_the_kubelet_proxy_when_the_volumes_check_is_off() => (!_helm || !_manifest.Contains("nodes/proxy", StringComparison.Ordinal)).ShouldBeTrue();
    [Fact] void should_render_nothing_of_it_when_none_is_asked_for() => (!_helm || !_without.Contains("Watchdog__", StringComparison.Ordinal)).ShouldBeTrue();

    static async Task<string> Render(string chart, StageManagerOperatorArgs args)
    {
        var values = Path.Combine(Path.GetTempPath(), $"stage-manager-values-{Guid.NewGuid():N}.json");
        try
        {
            // JSON is valid YAML, which keeps this free of a YAML writer.
            await File.WriteAllTextAsync(values, JsonSerializer.Serialize(StageManagerOperatorValues.Render(args)));
            var result = await Helm("template", "stage-manager", chart, "--namespace", "stage-manager", "--values", values, "--include-crds=false");
            return result.Exit == 0 ? result.Output : $"helm failed: {result.Output}";
        }
        finally
        {
            File.Delete(values);
        }
    }

    static string? FindChart()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var chart = Path.Combine(directory.FullName, "Source", "Helm", "showrunner-operator");
            if (File.Exists(Path.Combine(chart, "Chart.yaml")))
            {
                return chart;
            }
        }

        return null;
    }

    static async Task<(int Exit, string Output)> Helm(params string[] arguments)
    {
        var start = new ProcessStartInfo("helm") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, process.ExitCode == 0 ? await output : await error);
    }

    bool Holds(string text) => !_helm || _manifest.Contains(text, StringComparison.Ordinal);
}
#endif
