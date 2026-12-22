// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// The names environments and their enrollments go by.
/// </summary>
public static class ControlRoomEnvironmentIds
{
    /// <summary>
    /// Whether a value can name an environment: a lowercase DNS label, which is also the identity in its certificate.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    public static bool IsValid(string? value) => value is { Length: > 0 and <= 63 } && IsEdge(value[0]) && IsEdge(value[^1]) && value.All(_ => IsEdge(_) || _ == '-');

    /// <summary>
    /// Makes a new enrollment id for an environment. It names the environment, so an unauthenticated redeem finds the stream to read.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The enrollment id.</returns>
    public static string NewEnrollmentId(string environment) => environment + "." + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));

    /// <summary>
    /// Reads the environment out of an enrollment id.
    /// </summary>
    /// <param name="enrollmentId">The enrollment id.</param>
    /// <returns>The environment, or <see langword="null"/> when the id is not one of ours.</returns>
    public static string? EnvironmentOf(string enrollmentId)
    {
        var dot = enrollmentId.IndexOf('.', StringComparison.Ordinal);
        var environment = dot > 0 ? enrollmentId[..dot] : null;
        return IsValid(environment) ? environment : null;
    }

    static bool IsEdge(char character) => character is (>= 'a' and <= 'z') or (>= '0' and <= '9');
}
