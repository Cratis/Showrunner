// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// Decides which images of a node the operator no longer needs. It is a pure function of what the cluster says, so that what it removes can be specified.
/// </summary>
/// <remarks>
/// <para>
/// A version of a workload is what its pods run: the set of images of a revision. The newest versions are kept, as many as the retention says, and a revision
/// that only changed the configuration but runs the same images counts with the one it repeats, so a configuration change does not push the previous
/// version out. The current version is the newest, so a retention of 2 keeps the current and the previous version.
/// </para>
/// <para>
/// Only images of repositories a managed workload runs are candidates, and an image a container on the node uses is never removed, whatever the history says.
/// </para>
/// </remarks>
public static class RetentionPlanner
{
    /// <summary>
    /// Plans the removals of a node.
    /// </summary>
    /// <param name="workloads">The workloads the operator renders, with their revisions.</param>
    /// <param name="running">The images the containers on this node use: references, digests and image ids as the pod statuses report them.</param>
    /// <param name="images">The images on the node.</param>
    /// <param name="defaultKeep">How many versions a workload keeps that does not say.</param>
    /// <returns>The plan.</returns>
    public static RetentionPlan Plan(IReadOnlyList<ManagedWorkload> workloads, IReadOnlyCollection<string> running, IReadOnlyList<NodeImage> images, int defaultKeep)
    {
        var repositories = new HashSet<string>(StringComparer.Ordinal);
        var keptVersions = new HashSet<string>(StringComparer.Ordinal);

        foreach (var workload in workloads)
        {
            foreach (var revision in workload.Revisions)
            {
                foreach (var image in revision.Images)
                {
                    if (ImageReference.Parse(image) is { } reference)
                    {
                        repositories.Add(reference.Repository);
                    }
                }
            }

            foreach (var version in NewestVersions(workload, defaultKeep))
            {
                keptVersions.Add(version);
            }
        }

        var inUse = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in running)
        {
            inUse.Add(ImageReference.Parse(item)?.Version ?? item.Trim());
        }

        var remove = new List<ImageRemoval>();
        var kept = 0;
        foreach (var image in images)
        {
            var references = image.Tags.Concat(image.Digests).Select(ImageReference.Parse).OfType<ImageReference>().ToList();
            if (!references.Exists(reference => repositories.Contains(reference.Repository)))
            {
                continue;
            }

            if (inUse.Contains(image.Id) || references.Exists(reference => inUse.Contains(reference.Version)))
            {
                kept++;
                continue;
            }

            if (references.Exists(reference => keptVersions.Contains(reference.Version)))
            {
                kept++;
                continue;
            }

            remove.Add(new ImageRemoval(image, $"not one of the newest versions of a workload, and no container on the node uses it ({string.Join(", ", references.Select(reference => reference.Version))})"));
        }

        return new RetentionPlan(remove, kept, repositories.Count);
    }

    /// <summary>
    /// Finds the images of the newest versions of a workload.
    /// </summary>
    /// <param name="workload">The workload.</param>
    /// <param name="defaultKeep">How many versions to keep when the workload does not say.</param>
    /// <returns>The version texts of those images.</returns>
    static IEnumerable<string> NewestVersions(ManagedWorkload workload, int defaultKeep)
    {
        var keep = Math.Max(1, workload.Keep ?? defaultKeep);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var revision in workload.Revisions.OrderByDescending(revision => revision.Number))
        {
            var versions = revision.Images
                .Select(ImageReference.Parse)
                .OfType<ImageReference>()
                .Select(reference => reference.Version)
                .Order(StringComparer.Ordinal)
                .ToList();
            if (versions.Count == 0 || !seen.Add(string.Join('|', versions)))
            {
                continue;
            }

            foreach (var version in versions)
            {
                yield return version;
            }

            if (seen.Count >= keep)
            {
                yield break;
            }
        }
    }
}
