// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The enrollment code of a certificate authority, as Chronicle's federation authority hands it out: where to ask, which authority to trust and
/// the one-time secret. It is the same format whatever it enrolls, a Chronicle kernel or a control room.
/// </summary>
/// <param name="Endpoint">The public endpoint of the authority.</param>
/// <param name="AuthorityFingerprint">The SHA-256 fingerprint of the authority certificate, as lowercase hex.</param>
/// <param name="EnrollmentId">The id of the enrollment.</param>
/// <param name="Secret">The one-time secret.</param>
public record ControlRoomEnrollmentCode(string Endpoint, string AuthorityFingerprint, string EnrollmentId, string Secret)
{
    const string Prefix = "cfe1.";

    /// <summary>
    /// Reads a code.
    /// </summary>
    /// <param name="value">The text of the code.</param>
    /// <param name="code">The code, when it could be read.</param>
    /// <returns>True when the text is a code.</returns>
    public static bool TryParse(string? value, out ControlRoomEnrollmentCode code)
    {
        code = null!;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || !trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            var padded = trimmed[Prefix.Length..].Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
            using var document = JsonDocument.Parse(Convert.FromBase64String(padded));
            var root = document.RootElement;
            var endpoint = root.GetProperty("e").GetString();
            var fingerprint = root.GetProperty("f").GetString();
            var id = root.GetProperty("i").GetString();
            var secret = root.GetProperty("s").GetString();
            if (string.IsNullOrEmpty(endpoint)
                || string.IsNullOrEmpty(fingerprint)
                || string.IsNullOrEmpty(id)
                || string.IsNullOrEmpty(secret)
                || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps)
            {
                return false;
            }

            code = new(endpoint, fingerprint.ToLowerInvariant(), id, secret);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or KeyNotFoundException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes the code.
    /// </summary>
    /// <returns>The text of the code, shown to a person once.</returns>
    public string Format()
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string> { ["e"] = Endpoint, ["f"] = AuthorityFingerprint, ["i"] = EnrollmentId, ["s"] = Secret });
        return Prefix + Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <inheritdoc/>
    public override string ToString() => $"ControlRoomEnrollmentCode {{ Endpoint = {Endpoint}, EnrollmentId = {EnrollmentId}, Secret = *** }}";
}
