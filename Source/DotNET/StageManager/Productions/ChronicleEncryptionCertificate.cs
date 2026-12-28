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
internal sealed class ChronicleEncryptionCertificate(IProductionCluster cluster, TimeProvider time)
{
    internal const string ActiveCertificate = "active.p12";
    internal const string ActivePassword = "active.password";

    static readonly Version _firstVersionWithPrevious = new(16, 34, 0);

    internal static string PreviousCertificate(int index) => $"previous-{index.ToString(CultureInfo.InvariantCulture)}.p12";

    internal static string PreviousPassword(int index) => $"previous-{index.ToString(CultureInfo.InvariantCulture)}.password";

    internal static bool UsesTlsKeystore(string chronicleVersion) => Version.TryParse(chronicleVersion, out var version) && version < _firstVersionWithPrevious;

    internal async Task<(bool CanStart, int? PreviousCount)> EnsureAsync(Production production, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = ProductionNames.For(production);
        if (UsesTlsKeystore(production.Spec.Version))
        {
            status.Set(ProductionConditions.EncryptionCertificateReady, false, "ChronicleTooOld", "Chronicle versions earlier than 16.34.0 use the TLS keystore for encryption.");
            return (true, null);
        }

        var stored = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleEncryption, cancellationToken);
        if (stored is null)
        {
            var tls = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleTls, cancellationToken);
            var keystore = Entry(tls, ProductionCertificates.KeystoreKey);
            var password = keystore is null ? null : await ReadTlsPasswordAsync(cluster, names, cancellationToken);
            if (keystore is not null && password is null)
            {
                status.Set(ProductionConditions.EncryptionCertificateReady, false, "KeystorePasswordMissing", $"Restore the Secret '{names.KeystorePassword}', or remove '{names.ChronicleTls}' if the old data is not needed.");
                return (false, null);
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

            // The Secret read back is authoritative, including when a concurrent creator won.
            stored = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleEncryption, cancellationToken);
        }

        var (previousCount, missing) = CheckEntries(stored);
        if (missing is not null)
        {
            status.Set(ProductionConditions.EncryptionCertificateReady, false, "Incomplete", $"The Secret '{names.ChronicleEncryption}' is missing a non-empty '{missing}' entry.");
            return (false, null);
        }

        status.Set(ProductionConditions.EncryptionCertificateReady, true, "Available", $"Chronicle's encryption certificate is in the Secret '{names.ChronicleEncryption}'.");
        return (true, previousCount);
    }

    internal static async Task<byte[]?> ReadTlsPasswordAsync(IProductionCluster cluster, ProductionNames names, CancellationToken cancellationToken) =>
        Entry(await cluster.GetSecretDataAsync(names.Namespace, names.KeystorePassword, cancellationToken), ProductionCertificates.KeystorePasswordKey);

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
}
