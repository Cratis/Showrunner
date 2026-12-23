// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// One pass of the image retention of a node: read the cluster, ask the runtime, plan, and remove. It never removes on partial knowledge: a failed read
/// ends the pass, and a cluster that runs nothing is not a reason to remove everything.
/// </summary>
/// <param name="reader">The reader of the cluster.</param>
/// <param name="runtime">The container runtime.</param>
/// <param name="settings">The settings.</param>
/// <param name="logger">The logger.</param>
public sealed class ImageRetentionPass(WorkloadReader reader, IContainerRuntime runtime, ImageRetentionSettings settings, ILogger logger)
{
    /// <summary>
    /// Makes one pass.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What it did.</returns>
    public async Task<PassResult> Run(CancellationToken cancellationToken)
    {
        var workloads = await reader.Workloads(cancellationToken);
        if (workloads.Count == 0 || workloads.All(workload => workload.Revisions.Count == 0))
        {
            logger.NothingManaged();
            return new PassResult(0, 0, 0, 0, "the operator runs no workload with a history");
        }

        var running = await reader.Running(settings.Node, cancellationToken);
        var images = await runtime.ListImages(cancellationToken);
        var plan = RetentionPlanner.Plan(workloads, running, images, settings.Keep);
        logger.Planned(plan.Remove.Count, plan.Kept, plan.Repositories, settings.Keep, settings.DryRun);

        var removed = 0;
        var failed = 0;
        long freed = 0;
        foreach (var removal in plan.Remove)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (settings.DryRun)
            {
                logger.WouldRemove(removal.Image.Id, removal.Image.SizeBytes, removal.Reason);
                continue;
            }

            try
            {
                await runtime.RemoveImage(removal.Image.Id, cancellationToken);
                removed++;
                freed += removal.Image.SizeBytes;
                logger.Removed(removal.Image.Id, removal.Image.SizeBytes, removal.Reason);
            }
            catch (ContainerRuntimeException error)
            {
                // An image a container started to use since the list is refused by the runtime, which is the right answer.
                failed++;
                logger.RemoveFailed(removal.Image.Id, error.Message);
            }
        }

        logger.Finished(removed, failed, freed);
        return new PassResult(plan.Remove.Count, removed, failed, freed, null);
    }
}
