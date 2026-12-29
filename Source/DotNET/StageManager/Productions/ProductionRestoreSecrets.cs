// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// The Secrets of a <see cref="Production"/> that a restore of its data needs. Stage Manager generates a new value for one that is gone, which the restored data does not match.
/// </summary>
internal static class ProductionRestoreSecrets
{
    /// <summary>
    /// Gets the names of the Secrets. Chronicle without a dedicated encryption certificate encrypts with its TLS keystore, so it needs that and its password instead.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyList<string> For(Production production)
    {
        var names = ProductionNames.For(production);
        string[] encryption = ChronicleEncryptionCertificate.UsesTlsKeystore(production.Spec.Version)
            ? [names.ChronicleTls, names.KeystorePassword]
            : [names.ChronicleEncryption];
        return [names.FederationKey, names.Credentials, names.OperatorClient, .. encryption];
    }
}
