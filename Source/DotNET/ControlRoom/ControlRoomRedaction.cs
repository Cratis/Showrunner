// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Text after redaction.
/// </summary>
/// <param name="Text">The text, with what was secret masked.</param>
/// <param name="Count">How many values were masked.</param>
public record ControlRoomRedaction(string Text, int Count);
