// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// Keeps the authority in two files in a folder, for a host with a persistent volume or for development.
/// </summary>
/// <param name="directory">The folder to keep the files in.</param>
public class FileControlRoomKeyStore(string directory) : IControlRoomKeyStore
{
    const string CertificateFile = "authority.crt";
    const string KeyFile = "authority.key";

    /// <inheritdoc/>
    public async Task<ControlRoomKeys?> Load(CancellationToken cancellationToken)
    {
        var certificate = Path.Combine(directory, CertificateFile);
        var key = Path.Combine(directory, KeyFile);
        return File.Exists(certificate) && File.Exists(key)
            ? new(await File.ReadAllTextAsync(certificate, cancellationToken), await File.ReadAllTextAsync(key, cancellationToken))
            : null;
    }

    /// <inheritdoc/>
    public async Task<bool> TryCreate(ControlRoomKeys keys, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        var key = Path.Combine(directory, KeyFile);
        try
        {
            // The key is created exclusively, so one process wins; the certificate is written after it.
            await using var stream = new FileStream(key, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync(keys.PrivateKeyPem.AsMemory(), cancellationToken);
        }
        catch (IOException) when (File.Exists(key))
        {
            return false;
        }

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(key, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        await File.WriteAllTextAsync(Path.Combine(directory, CertificateFile), keys.CertificatePem, cancellationToken);
        return true;
    }
}
