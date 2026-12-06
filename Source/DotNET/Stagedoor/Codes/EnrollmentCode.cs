// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Showrunner.Stagedoor.Codes;

/// <summary>
/// What one component needs to enroll: the address of the authority, the fingerprint of its root, the enrollment and its one-time secret. It is single use.
/// </summary>
/// <param name="Endpoint">The https address of the authority.</param>
/// <param name="RootFingerprint">The SHA-256 fingerprint of the authority root, as hex.</param>
/// <param name="EnrollmentId">The enrollment.</param>
/// <param name="Secret">The one-time secret.</param>
/// <param name="Role">The role the enrollment is for.</param>
public sealed record EnrollmentCode(string Endpoint, string RootFingerprint, Guid EnrollmentId, string Secret, string Role)
{
    const string Prefix = "sd1.";

    /// <summary>
    /// Writes the code as text.
    /// </summary>
    /// <returns>The code.</returns>
    public string Format() => Prefix + Base64Url(JsonSerializer.SerializeToUtf8Bytes(new Wire(Endpoint, RootFingerprint, EnrollmentId, Secret, Role)));

    /// <summary>
    /// Reads a code.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="code">The code, when it reads.</param>
    /// <returns>True when it is a well formed code.</returns>
    public static bool TryParse(string? text, out EnrollmentCode code)
    {
        code = default!;
        if (text?.StartsWith(Prefix, StringComparison.Ordinal) != true)
        {
            return false;
        }

        try
        {
            var wire = JsonSerializer.Deserialize<Wire>(FromBase64Url(text[Prefix.Length..]));
            if (wire is null || !Uri.TryCreate(wire.E, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
                || string.IsNullOrEmpty(wire.F) || string.IsNullOrEmpty(wire.S) || wire.I == Guid.Empty || !StagedoorRole.IsValid(wire.R))
            {
                return false;
            }

            code = new(wire.E, wire.F, wire.I, wire.S, wire.R);
            return true;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes bytes as base64url.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The text.</returns>
    internal static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Reads base64url.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] FromBase64Url(string text)
    {
        var padded = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '='));
    }

    /// <summary>
    /// The shape the code has inside its text.
    /// </summary>
    /// <param name="E">The endpoint.</param>
    /// <param name="F">The fingerprint.</param>
    /// <param name="I">The enrollment.</param>
    /// <param name="S">The secret.</param>
    /// <param name="R">The role.</param>
    sealed record Wire(string E, string F, Guid I, string S, string R);
}
