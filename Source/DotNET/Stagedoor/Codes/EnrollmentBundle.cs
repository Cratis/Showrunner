// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Showrunner.Stagedoor.Codes;

/// <summary>
/// The one string a person pastes: one <see cref="EnrollmentCode"/> per role. A setup page redeems the parts it has a handler for and reports the rest.
/// </summary>
/// <param name="Codes">The codes, one per role.</param>
public sealed record EnrollmentBundle(IReadOnlyList<EnrollmentCode> Codes)
{
    const string Prefix = "sdb1.";

    /// <summary>
    /// Writes the bundle as text.
    /// </summary>
    /// <returns>The bundle.</returns>
    public string Format() => Prefix + EnrollmentCode.Base64Url(JsonSerializer.SerializeToUtf8Bytes(Codes.Select(code => code.Format()).ToArray()));

    /// <summary>
    /// Reads a bundle, or a single code, which is a bundle of one.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="bundle">The bundle, when it reads.</param>
    /// <returns>True when every part is a well formed code and no role appears twice.</returns>
    public static bool TryParse(string? text, out EnrollmentBundle bundle)
    {
        bundle = default!;
        if (EnrollmentCode.TryParse(text, out var single))
        {
            bundle = new([single]);
            return true;
        }

        if (text?.StartsWith(Prefix, StringComparison.Ordinal) != true)
        {
            return false;
        }

        try
        {
            var parts = JsonSerializer.Deserialize<string[]>(EnrollmentCode.FromBase64Url(text[Prefix.Length..]));
            if (parts is null || parts.Length == 0)
            {
                return false;
            }

            var codes = new List<EnrollmentCode>();
            foreach (var part in parts)
            {
                if (!EnrollmentCode.TryParse(part, out var code) || codes.Exists(existing => existing.Role == code.Role))
                {
                    return false;
                }

                codes.Add(code);
            }

            bundle = new(codes);
            return true;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or ArgumentException)
        {
            return false;
        }
    }
}
