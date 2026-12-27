// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What an environment's policy says about one capability, as <c>describe</c> reports it.
/// </summary>
/// <param name="Grantable">Whether it may be granted at all.</param>
/// <param name="Holders">The holder kinds it may be granted to.</param>
/// <param name="MaximumMinutes">The longest a grant of it may last, or zero for no ceiling.</param>
/// <param name="WithHolder">Whether a grant of it may last as long as its holder.</param>
/// <param name="NeedsSecondApprover">Whether a second person must approve a grant of it.</param>
public record ControlRoomPolicyRule(bool Grantable, IReadOnlyList<string> Holders, int MaximumMinutes, bool WithHolder, bool NeedsSecondApprover);
