// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The size limits of answers. Every operation has a byte cap well below the host's own 4 MiB limit, and a page size, so that one answer cannot fill a model's context.
/// </summary>
public static class ControlRoomBounds
{
    /// <summary>The most bytes of text one answer carries.</summary>
    public const int MaximumTextBytes = 256 * 1024;

    /// <summary>The most items one page of a list carries.</summary>
    public const int MaximumPageSize = 200;

    /// <summary>The page size when the request does not say.</summary>
    public const int DefaultPageSize = 50;

    /// <summary>
    /// Cuts text to at most a number of bytes of UTF-8, at a character boundary.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maximumBytes">The most bytes.</param>
    /// <returns>The text, and whether it was cut.</returns>
    public static (string Text, bool Truncated) Truncate(string text, int maximumBytes = MaximumTextBytes)
    {
        if (Encoding.UTF8.GetByteCount(text) <= maximumBytes)
        {
            return (text, false);
        }

        var bytes = Encoding.UTF8.GetBytes(text);
        var end = maximumBytes;

        // Step back from a continuation byte so a character is never cut in two.
        while (end > 0 && (bytes[end] & 0xC0) == 0x80)
        {
            end--;
        }

        return (Encoding.UTF8.GetString(bytes, 0, end), true);
    }

    /// <summary>
    /// Clamps a requested page size.
    /// </summary>
    /// <param name="requested">The size asked for, or zero or less for the default.</param>
    /// <returns>A size between one and <see cref="MaximumPageSize"/>.</returns>
    public static int PageSize(int requested) => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaximumPageSize);
}
