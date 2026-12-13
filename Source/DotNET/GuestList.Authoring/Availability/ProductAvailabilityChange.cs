// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.GuestList.Contracts.Availability;

namespace Cratis.Showrunner.GuestList.Authoring.Availability;

/// <summary>
/// What one fact a product reported changed in what an environment declares. A fact is about one thing, so it adds, removes
/// or changes exactly one item.
/// </summary>
/// <param name="Environment">The environment the product reported from.</param>
/// <param name="At">When it was reported.</param>
/// <param name="Added">What the model declares now and did not before.</param>
/// <param name="Removed">What the model declared before and does not now.</param>
/// <param name="Changed">What the model declares both before and now, but differently.</param>
public record ProductAvailabilityChange(
    EnvironmentName Environment,
    DateTimeOffset At,
    IEnumerable<DeclaredItem> Added,
    IEnumerable<DeclaredItem> Removed,
    IEnumerable<DeclaredItem> Changed);
