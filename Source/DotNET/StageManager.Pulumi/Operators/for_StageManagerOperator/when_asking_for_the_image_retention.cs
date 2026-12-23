// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG && NET11_0_OR_GREATER
using System.Diagnostics;
using System.Text.Json;

namespace Cratis.Showrunner.StageManager.Pulumi.Operators.for_StageManagerOperator;

/// <summary>
/// A deployment asks for the image retention of the nodes by passing its arguments. What it says is run through <c>helm template</c> of the chart in this
/// repository, so a value that drifted from the chart is a setting that does not arrive at the DaemonSet. It does nothing when helm is not on the PATH.
/// </summary>
public class when_asking_for_the_image_retention : Specification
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
            ImageRetention = new StageManagerImageRetentionArgs { Keep = 3, Interval = "30m", DryRun = true }
        });
        _without = await Render(chart, new StageManagerOperatorArgs { Version = "9.8.7" });
    }

    [Fact] void should_run_a_daemon_set() => Holds("kind: DaemonSet").ShouldBeTrue();
    [Fact] void should_run_the_job_image_of_the_version_in_its_retention_mode() => Holds("image: \"cratis/showrunner-watchdog-job-image:9.8.7\"\n          imagePullPolicy: IfNotPresent\n          args: [\"image-retention\"]").ShouldBeTrue();
    [Fact] void should_keep_what_the_deployment_says() => Holds("- name: IMAGE_RETENTION_KEEP\n              value: \"3\"").ShouldBeTrue();
    [Fact] void should_look_as_often_as_the_deployment_says() => Holds("- name: IMAGE_RETENTION_INTERVAL\n              value: \"30m\"").ShouldBeTrue();
    [Fact] void should_only_log_when_asked_to() => Holds("- name: IMAGE_RETENTION_DRY_RUN\n              value: \"true\"").ShouldBeTrue();
    [Fact] void should_list_deployments_and_replica_sets_and_nothing_more() => Holds("resources: [\"deployments\", \"replicasets\"]\n    verbs: [\"list\"]").ShouldBeTrue();
    [Fact] void should_list_pods_and_nothing_more() => Holds("- apiGroups: [\"\"]\n    resources: [\"pods\"]\n    verbs: [\"list\"]").ShouldBeTrue();
    [Fact] void should_render_nothing_of_it_when_none_is_asked_for() => (!_helm || !_without.Contains("image-retention", StringComparison.Ordinal)).ShouldBeTrue();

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
