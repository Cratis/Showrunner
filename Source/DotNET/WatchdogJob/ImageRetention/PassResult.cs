// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// What one pass did.
/// </summary>
/// <param name="Planned">How many images were not kept.</param>
/// <param name="Removed">How many of them were removed.</param>
/// <param name="Failed">How many could not be removed.</param>
/// <param name="FreedBytes">The size of the images removed.</param>
/// <param name="Skipped">Why nothing was decided, or <see langword="null"/> when a plan was made.</param>
public sealed record PassResult(int Planned, int Removed, int Failed, long FreedBytes, string? Skipped);
