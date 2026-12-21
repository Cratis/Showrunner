// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Names and defaults that follow from the spec of a control room.
/// </summary>
public static class ControlRoomNames
{
    /// <summary>
    /// Gets the name of the Secret that holds the certificate of a control room.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <returns>The name.</returns>
    public static string CertificateSecret(ControlRoom controlRoom) =>
        string.IsNullOrWhiteSpace(controlRoom.Spec.CertificateSecretName) ? controlRoom.Metadata.Name + "-tunnel" : controlRoom.Spec.CertificateSecretName;

    /// <summary>
    /// Gets the namespaces a control room may report on and act in.
    /// </summary>
    /// <param name="controlRoom">The <see cref="ControlRoom"/>.</param>
    /// <returns>The namespaces.</returns>
    public static IReadOnlyList<string> Namespaces(ControlRoom controlRoom) =>
        controlRoom.Spec.Namespaces.Count > 0 ? [.. controlRoom.Spec.Namespaces] : [controlRoom.Metadata.NamespaceProperty];
}
