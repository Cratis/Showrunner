// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The control room's part of a pasted bundle: how far it is trusted and the address its own code names.
/// </summary>
/// <param name="Trust">How far it is trusted.</param>
/// <param name="Address">The address of the control plane the code names, or empty when the part is not handed on.</param>
sealed record ControlRoomPart(ControlRoomPartTrust Trust, string Address);
