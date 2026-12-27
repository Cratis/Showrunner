// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// An answer that is text, such as a log or the output of a command, after it was redacted and bounded in the environment.
/// </summary>
/// <param name="Text">The text.</param>
/// <param name="Redacted">How many values were masked in it.</param>
/// <param name="Truncated">Whether it was cut to fit the byte cap of its operation.</param>
/// <param name="Bytes">The size of <paramref name="Text"/> in bytes.</param>
public record ControlRoomTextAnswer(string Text, int Redacted, bool Truncated, int Bytes) : IControlRoomBoundedAnswer
{
    /// <summary>
    /// Makes the bounded, redacted answer for some text.
    /// </summary>
    /// <param name="text">The raw text.</param>
    /// <param name="maximumBytes">The byte cap.</param>
    /// <returns>The answer.</returns>
    public static ControlRoomTextAnswer Of(string text, int maximumBytes = ControlRoomBounds.MaximumTextBytes)
    {
        // Redact before cutting, so a secret cut in half is not left half-visible.
        var redaction = ControlRoomRedactor.Redact(text);
        var (cut, truncated) = ControlRoomBounds.Truncate(redaction.Text, maximumBytes);
        return new(cut, redaction.Count, truncated, System.Text.Encoding.UTF8.GetByteCount(cut));
    }
}
