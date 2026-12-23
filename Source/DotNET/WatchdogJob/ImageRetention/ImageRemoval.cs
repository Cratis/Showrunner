// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// An image to remove, and why.
/// </summary>
/// <param name="Image">The image.</param>
/// <param name="Reason">Why it is not kept, for the log.</param>
public sealed record ImageRemoval(NodeImage Image, string Reason);
