// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Operations.Cluster;

/// <summary>
/// What the kubelet reports about the disks of one node.
/// </summary>
/// <param name="FsCapacityBytes">The capacity of the node's root file system.</param>
/// <param name="FsUsedBytes">The bytes used on the root file system.</param>
/// <param name="ImageFsCapacityBytes">The size of the file system that holds container images, or 0 when the kubelet does not say.</param>
/// <param name="ImageFsUsedBytes">The bytes used on the image file system.</param>
public sealed record NodeStats(long FsCapacityBytes, long FsUsedBytes, long ImageFsCapacityBytes, long ImageFsUsedBytes);
