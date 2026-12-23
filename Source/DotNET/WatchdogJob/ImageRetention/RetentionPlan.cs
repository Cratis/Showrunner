// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// What one pass decided.
/// </summary>
/// <param name="Remove">The images to remove.</param>
/// <param name="Kept">How many images of the managed repositories stay.</param>
/// <param name="Repositories">How many repositories the operator runs.</param>
public sealed record RetentionPlan(IReadOnlyList<ImageRemoval> Remove, int Kept, int Repositories);
