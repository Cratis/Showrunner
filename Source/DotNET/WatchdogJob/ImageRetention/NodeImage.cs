// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// An image on a node, as the container runtime lists it.
/// </summary>
/// <param name="Id">The image id.</param>
/// <param name="Tags">Its tags, as full references.</param>
/// <param name="Digests">Its digests, as full references.</param>
/// <param name="SizeBytes">Its size on disk.</param>
public sealed record NodeImage(string Id, IReadOnlyList<string> Tags, IReadOnlyList<string> Digests, long SizeBytes);
