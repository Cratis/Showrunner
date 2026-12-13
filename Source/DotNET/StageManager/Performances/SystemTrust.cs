// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The public root certificates the operator trusts. AuthProxy trusts only the bundle it is given for every host it signs identity to, which includes the public host of the Performance when it hands out invitations, so the bundle carries these next to the Performance's own authority.
/// </summary>
public static class SystemTrust
{
    static readonly Lazy<string> _roots = new(Read);

    /// <summary>
    /// Gets the root certificates in PEM, in a fixed order, or an empty string when the operator has none.
    /// </summary>
    public static string Roots => _roots.Value;

    static string Read()
    {
        try
        {
            using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
            store.Open(OpenFlags.OpenExistingOnly);
            var roots = new StringBuilder();
            foreach (var certificate in store.Certificates.OrderBy(certificate => certificate.Thumbprint, StringComparer.Ordinal))
            {
                roots.AppendLine(certificate.ExportCertificatePem());
                certificate.Dispose();
            }

            return roots.ToString();
        }
        catch (CryptographicException)
        {
            return string.Empty;
        }
    }
}
