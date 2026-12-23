// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// A reference to a container image in the one spelling the container runtime reports: the registry and the full path of the repository, then a tag or a digest.
/// A Deployment may say <c>cratis/stage:1.2</c> where the runtime says <c>docker.io/cratis/stage:1.2</c>, and the two must compare equal.
/// </summary>
/// <param name="Repository">The registry and path, such as <c>ghcr.io/keldakraft/app</c>.</param>
/// <param name="Tag">The tag, or <see langword="null"/> when the reference is by digest.</param>
/// <param name="Digest">The digest, such as <c>sha256:...</c>, or <see langword="null"/> when the reference is by tag.</param>
public sealed record ImageReference(string Repository, string? Tag, string? Digest)
{
    const string DefaultRegistry = "docker.io";

    /// <summary>
    /// Gets the text that identifies the version this reference names: the repository with the tag, or with the digest.
    /// </summary>
    public string Version => Digest is not null ? $"{Repository}@{Digest}" : $"{Repository}:{Tag ?? "latest"}";

    /// <summary>
    /// Reads a reference the way a Deployment, a pod status or the container runtime writes it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The reference, or <see langword="null"/> when the text is not a reference to an image (empty, or an image id such as <c>sha256:...</c>).</returns>
    public static ImageReference? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var value = text.Trim();

        // The runtime of an older cluster prefixes the image id of a pod status.
        foreach (var prefix in new[] { "docker-pullable://", "docker://", "containerd://" })
        {
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                value = value[prefix.Length..];
            }
        }

        string? digest = null;
        var at = value.IndexOf('@', StringComparison.Ordinal);
        if (at >= 0)
        {
            digest = value[(at + 1)..];
            value = value[..at];
        }

        // An image id is not a reference: it names no repository.
        if (value.Length == 0 || (digest is null && value.StartsWith("sha256:", StringComparison.Ordinal)))
        {
            return null;
        }

        string? tag = null;
        var lastSlash = value.LastIndexOf('/');
        var colon = value.LastIndexOf(':');
        if (colon > lastSlash)
        {
            tag = value[(colon + 1)..];
            value = value[..colon];
        }

        var firstSlash = value.IndexOf('/', StringComparison.Ordinal);
        var registry = DefaultRegistry;
        var path = value;
        if (firstSlash > 0)
        {
            var head = value[..firstSlash];
            if (head.Contains('.', StringComparison.Ordinal) || head.Contains(':', StringComparison.Ordinal) || head == "localhost")
            {
                registry = head;
                path = value[(firstSlash + 1)..];
            }
        }

        if (registry == DefaultRegistry && !path.Contains('/', StringComparison.Ordinal))
        {
            path = $"library/{path}";
        }

        if (registry == "index.docker.io" || registry == "registry-1.docker.io")
        {
            registry = DefaultRegistry;
        }

        return new ImageReference($"{registry}/{path}", digest is null ? tag ?? "latest" : tag, digest);
    }
}
