// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace Cratis.Showrunner.StageManager.Understudies.Discovery;

/// <summary>
/// Encodes a single Vault path segment as Chronicle does in its <c>k1</c> layout.
/// </summary>
internal static class ChronicleVaultPathSegment
{
    /// <summary>
    /// Escapes each non-literal UTF-8 byte, including a final dot, as a tilde and two uppercase hex digits.
    /// </summary>
    /// <param name="name">The name to encode.</param>
    /// <returns>The encoded segment.</returns>
    public static string Encode(string name)
    {
        var bytes = Encoding.UTF8.GetBytes(name);
        var segment = new StringBuilder(bytes.Length);
        for (var index = 0; index < bytes.Length; index++)
        {
            var value = (char)bytes[index];
            var keepLiteral = value == '.' ? index < bytes.Length - 1 : IsLiteral(value);
            if (keepLiteral)
            {
                segment.Append(value);
            }
            else
            {
                segment.Append('~').Append(bytes[index].ToString("X2", CultureInfo.InvariantCulture));
            }
        }

        return segment.ToString();
    }

    static bool IsLiteral(char value) => char.IsAsciiLetterOrDigit(value) || value is '-' or '_' or '@' or '+' or '=' or ',' or ':' or '$';
}
