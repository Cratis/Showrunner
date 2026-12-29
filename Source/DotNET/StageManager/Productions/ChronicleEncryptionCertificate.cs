// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Writes the encryption certificate once, independently of TLS, and keeps the certificate that existing data depends on.
/// </summary>
/// <param name="cluster">The <see cref="IProductionCluster"/>.</param>
/// <param name="time">The <see cref="TimeProvider"/>.</param>
internal sealed class ChronicleEncryptionCertificate(IProductionCluster cluster, TimeProvider time)
{
    /// <summary>
    /// The entry that holds the certificate Chronicle encrypts with.
    /// </summary>
    internal const string ActiveCertificate = "active.p12";

    /// <summary>
    /// The entry that holds the password of that certificate.
    /// </summary>
    internal const string ActivePassword = "active.password";

    static readonly Version _firstVersionWithPrevious = new(16, 34);

    /// <summary>
    /// Gets the entry that holds an earlier certificate.
    /// </summary>
    /// <param name="index">The position among the previous certificates, from zero.</param>
    /// <returns>The name of the entry.</returns>
    internal static string PreviousCertificate(int index) => $"previous-{index.ToString(CultureInfo.InvariantCulture)}.p12";

    /// <summary>
    /// Gets the entry that holds the password of an earlier certificate.
    /// </summary>
    /// <param name="index">The position among the previous certificates, from zero.</param>
    /// <returns>The name of the entry.</returns>
    internal static string PreviousPassword(int index) => $"previous-{index.ToString(CultureInfo.InvariantCulture)}.password";

    /// <summary>
    /// Gets whether a version of Chronicle encrypts with the TLS keystore instead of a certificate of its own.
    /// </summary>
    /// <param name="chronicleVersion">The version of Chronicle, which can have a suffix or a digest as an image tag has.</param>
    /// <returns>True when the version is earlier than 16.34.0. False when the tag does not start with a version.</returns>
    internal static bool UsesTlsKeystore(string chronicleVersion) =>
        Version.TryParse(chronicleVersion.Split('-', '+', '@')[0], out var version) && version < _firstVersionWithPrevious;

    /// <summary>
    /// Reads the password of the TLS keystore.
    /// </summary>
    /// <param name="cluster">The <see cref="IProductionCluster"/> to read from.</param>
    /// <param name="names">The names of the Production's resources.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The password, or null when it is missing or empty.</returns>
    internal static async Task<byte[]?> ReadTlsPasswordAsync(IProductionCluster cluster, ProductionNames names, CancellationToken cancellationToken) =>
        Entry(await cluster.GetSecretDataAsync(names.Namespace, names.KeystorePassword, cancellationToken), ProductionCertificates.KeystorePasswordKey);

    /// <summary>
    /// Creates the encryption certificate when there is none, and checks that the Secret is complete.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <param name="status">The status to report to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether Chronicle can start, and how many earlier certificates the Secret holds. The count is null when Chronicle uses the TLS keystore.</returns>
    internal async Task<(bool CanStart, int? PreviousCount)> EnsureAsync(Production production, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = ProductionNames.For(production);
        var stored = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleEncryption, cancellationToken);

        // Checked for every version: an older one would drop the last reference to the lost Secret.
        if (stored is null && await cluster.StatefulSetUsesSecretAsync(names.Namespace, names.Chronicle, names.ChronicleEncryption, cancellationToken))
        {
            status.Set(ProductionConditions.EncryptionCertificateReady, false, "Missing", $"Restore the Secret '{names.ChronicleEncryption}' from a copy, and keep the Chronicle version at 16.34.0 or later. Only if the data it protects is not needed, delete the StatefulSet '{names.Chronicle}' to let Stage Manager generate a new certificate.");
            return (false, null);
        }

        if (UsesTlsKeystore(production.Spec.Version))
        {
            if (stored is not null)
            {
                status.Set(ProductionConditions.EncryptionCertificateReady, false, "DowngradeNotSupported", $"The Secret '{names.ChronicleEncryption}' exists. Set the Chronicle version back to 16.34.0 or later.");
                return (false, null);
            }

            status.Set(ProductionConditions.EncryptionCertificateReady, false, "ChronicleTooOld", "Chronicle versions earlier than 16.34.0 use the TLS keystore for encryption.");
            return (true, null);
        }

        if (stored is null && !await TryCreateAsync(production, names, status, cancellationToken))
        {
            return (false, null);
        }

        // The Secret read back is authoritative, including when a concurrent creator won.
        stored ??= await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleEncryption, cancellationToken);

        var (previousCount, missing) = CheckEntries(stored);
        if (missing is not null)
        {
            status.Set(ProductionConditions.EncryptionCertificateReady, false, "Incomplete", $"The Secret '{names.ChronicleEncryption}' is missing a non-empty '{missing}' entry.");
            return (false, null);
        }

        status.Set(ProductionConditions.EncryptionCertificateReady, true, "Available", $"Chronicle's encryption certificate is in the Secret '{names.ChronicleEncryption}'.");
        return (true, previousCount);
    }

    static byte[]? Entry(IReadOnlyDictionary<string, byte[]>? data, string key) =>
        data?.TryGetValue(key, out var value) == true && value is { Length: > 0 } ? value : null;

    static (int Count, string? Missing) CheckEntries(IReadOnlyDictionary<string, byte[]>? data)
    {
        if (data is null || Entry(data, ActiveCertificate) is null)
        {
            return (0, ActiveCertificate);
        }

        if (Entry(data, ActivePassword) is null)
        {
            return (0, ActivePassword);
        }

        var remaining = data.Keys.Count(key => key.StartsWith("previous-", StringComparison.Ordinal));
        var index = 0;
        while (remaining > 0)
        {
            var certificate = PreviousCertificate(index);
            if (Entry(data, certificate) is null)
            {
                return (index, certificate);
            }

            var password = PreviousPassword(index);
            if (Entry(data, password) is null)
            {
                return (index, password);
            }

            remaining -= 2;
            index++;
        }

        return (index, null);
    }

    static V1Secret Create(Production production, DateTimeOffset now, byte[]? keystore, byte[]? keystorePassword)
    {
        var names = ProductionNames.For(production);
        var password = GeneratedSecret.New();
        using var key = RSA.Create(3072);
        var request = new CertificateRequest("CN=Chronicle encryption", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(10));
        var data = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [ActiveCertificate] = certificate.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, password),
            [ActivePassword] = Encoding.UTF8.GetBytes(password)
        };
        if (keystore is not null && keystorePassword is not null)
        {
            data[PreviousCertificate(0)] = keystore;
            data[PreviousPassword(0)] = keystorePassword;
        }

        return new()
        {
            ApiVersion = "v1",
            Kind = "Secret",
            Type = "Opaque",

            // Kept with the data, not collected when the Production is deleted.
            Metadata = new() { Name = names.ChronicleEncryption, NamespaceProperty = names.Namespace, Labels = ProductionMetadata.Labels(production, "chronicle") },
            Data = data
        };
    }

    async Task<bool> TryCreateAsync(Production production, ProductionNames names, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var tls = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleTls, cancellationToken);
        var keystore = Entry(tls, ProductionCertificates.KeystoreKey);
        var password = keystore is null ? null : await ReadTlsPasswordAsync(cluster, names, cancellationToken);
        if (keystore is not null && password is null)
        {
            status.Set(ProductionConditions.EncryptionCertificateReady, false, "KeystorePasswordMissing", $"Restore the Secret '{names.KeystorePassword}', or remove '{names.ChronicleTls}' if the old data is not needed.");
            return false;
        }

        var proposed = Create(production, time.GetUtcNow(), keystore, password);
        try
        {
            await cluster.TryCreateSecretAsync(proposed, cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(proposed.Data[ActiveCertificate]);
            CryptographicOperations.ZeroMemory(proposed.Data[ActivePassword]);
        }

        return true;
    }
}
