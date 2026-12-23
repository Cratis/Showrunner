// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections;
using Cratis.Showrunner.Operations.Cluster;
using Cratis.Showrunner.Operations.Kubernetes.Rest;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// The image retention of a node, which the chart runs as a DaemonSet from the image of the watchdog job with the argument <c>image-retention</c>.
/// </summary>
public static class ImageRetentionProgram
{
    /// <summary>
    /// The argument that selects this mode of the job.
    /// </summary>
    public const string Argument = "image-retention";

    /// <summary>
    /// Runs until it is told to stop, or makes one pass when the settings say so.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="cancellationToken">Cancelled on SIGTERM.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> Run(ILogger logger, CancellationToken cancellationToken)
    {
        ImageRetentionSettings settings;
        try
        {
            var environment = Environment.GetEnvironmentVariables()
                .Cast<DictionaryEntry>()
                .ToDictionary(entry => (string)entry.Key, entry => entry.Value?.ToString() ?? string.Empty, StringComparer.Ordinal);
            settings = ImageRetentionSettings.FromEnvironment(environment);
        }
        catch (InvalidOperationException error)
        {
            logger.ConfigurationProblem(error.Message);
            return 1;
        }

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

        using var runtime = new CriContainerRuntime(settings.Socket);
        var pass = new ImageRetentionPass(new WorkloadReader(api), runtime, settings, logger);
        logger.Started(settings.Node, settings.Keep, settings.Interval.ToString(), settings.DryRun);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await pass.Run(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception error) when (error is ContainerRuntimeException or ClusterReadException or HttpRequestException or IOException or InvalidOperationException or System.Text.Json.JsonException)
            {
                // A pass that could not read everything removes nothing; the next one tries again.
                logger.Abandoned(error.Message);
                if (settings.Once)
                {
                    return 1;
                }
            }

            if (settings.Once)
            {
                return 0;
            }

            try
            {
                await Task.Delay(settings.Interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return 0;
    }
}
