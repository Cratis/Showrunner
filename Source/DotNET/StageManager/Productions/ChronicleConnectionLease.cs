// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Connections;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Keeps the CA file available for Chronicle client creation without writing the connection string to disk.
/// </summary>
/// <param name="connectionString">The Chronicle connection string.</param>
/// <param name="certificateAuthorityPath">The temporary CA file owned by this connection, if any.</param>
internal sealed class ChronicleConnectionLease(string connectionString, string? certificateAuthorityPath = null) : IDisposable
{
    /// <summary>
    /// Gets the connection string to use while this lease is alive.
    /// </summary>
    public string ConnectionString { get; } = connectionString;

    /// <summary>
    /// Requires TLS validation against the Production's CA, including for connection strings issued before validation was required.
    /// </summary>
    /// <param name="connectionString">The operator client connection string.</param>
    /// <param name="certificateAuthority">The Production's CA bundle in PEM.</param>
    /// <returns>The connection string and its CA file.</returns>
    public static ChronicleConnectionLease ForProduction(string connectionString, string certificateAuthority)
    {
        var builder = new ChronicleConnectionStringBuilder(connectionString)
        {
            CertificatePath = null,
            CertificatePassword = null,
            DisableTls = false,
            SkipTlsValidation = false
        };

        // The builder decodes credentials when parsing but emits them as supplied when building.
        builder.Username = builder.Username is { } username ? Uri.EscapeDataString(username) : null;
        builder.Password = builder.Password is { } password ? Uri.EscapeDataString(password) : null;
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, certificateAuthority);
            builder.CaCertificatePath = path;
            return new(builder.Build(), path);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (certificateAuthorityPath is not null)
        {
            File.Delete(certificateAuthorityPath);
        }
    }
}
