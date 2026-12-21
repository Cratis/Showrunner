// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The one code a person pastes to enroll an environment completely. It carries the code of each thing that enrolls with the authority, the Chronicle
/// kernel and the control room, so there is one enrollment to make and one to revoke. A plain Chronicle code is a bundle of the kernel's part only.
/// </summary>
/// <param name="Kernel">The code that enrolls the Chronicle kernel, or empty.</param>
/// <param name="ControlRoom">The code that enrolls the control room, or empty when the code enrolls only the kernel.</param>
/// <param name="Tunnel">The address of the control plane the control room opens its tunnel to, or empty when there is no control room.</param>
/// <param name="TunnelPin">The SHA-256 of the certificate the control plane's tunnel presents, as hex. The control room trusts that certificate and no other for the tunnel.</param>
public record ControlRoomEnrollmentBundle(string Kernel, string ControlRoom, string Tunnel = "", string TunnelPin = "")
{
    const string Prefix = "cro1.";

    /// <summary>
    /// Gets a value indicating whether the bundle enrolls a control room.
    /// </summary>
    public bool HasControlRoom => ControlRoom.Length > 0;

    /// <summary>
    /// Reads what a person pasted: a bundle, or a plain code that enrolls the kernel only.
    /// </summary>
    /// <param name="value">The pasted text.</param>
    /// <param name="bundle">The bundle, when it could be read.</param>
    /// <returns>True when the text is a bundle or a code.</returns>
    public static bool TryParse(string? value, out ControlRoomEnrollmentBundle bundle)
    {
        bundle = null!;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            bundle = new(trimmed, string.Empty, string.Empty, string.Empty);
            return true;
        }

        try
        {
            var padded = trimmed[Prefix.Length..].Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
            using var document = JsonDocument.Parse(Convert.FromBase64String(padded));
            var kernel = document.RootElement.TryGetProperty("k", out var k) ? k.GetString() : null;
            var controlRoom = document.RootElement.TryGetProperty("c", out var c) ? c.GetString() : null;
            if (string.IsNullOrEmpty(kernel) && string.IsNullOrEmpty(controlRoom))
            {
                return false;
            }

            var tunnel = document.RootElement.TryGetProperty("t", out var t) ? t.GetString() : null;
            var pin = document.RootElement.TryGetProperty("p", out var p) ? p.GetString() : null;
            bundle = new(kernel ?? string.Empty, controlRoom ?? string.Empty, tunnel ?? string.Empty, pin ?? string.Empty);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes the bundle as the one code a person pastes.
    /// </summary>
    /// <returns>The code.</returns>
    public string Format()
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string> { ["k"] = Kernel, ["c"] = ControlRoom, ["t"] = Tunnel, ["p"] = TunnelPin });
        return Prefix + Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <inheritdoc/>
    public override string ToString() => "ControlRoomEnrollmentBundle { Kernel = ***, ControlRoom = *** }";
}
