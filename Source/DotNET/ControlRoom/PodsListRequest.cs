// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The payload of <see cref="ControlRoomOperations.PodsList"/>.
/// </summary>
/// <param name="Namespace">The namespace, or empty for every namespace the control room may read.</param>
/// <param name="PageSize">The size of a page, bounded by <see cref="ControlRoomBounds.MaximumPageSize"/>.</param>
public record PodsListRequest(string Namespace, int PageSize = 0);
