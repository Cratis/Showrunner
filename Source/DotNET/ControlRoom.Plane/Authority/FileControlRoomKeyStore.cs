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
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(directory);
        }
        else
        {
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var key = Path.Combine(directory, KeyFile);
        try
        {
            // The key is created exclusively, so one process wins; the certificate is written after it.
            // The file is the owner's alone from the moment it exists: there is no time in which another account can read the key.
            var create = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows())
            {
                create.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            await using var stream = new FileStream(key, create);
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync(keys.PrivateKeyPem.AsMemory(), cancellationToken);
        }
        catch (IOException) when (File.Exists(key))
        {
            return false;
        }

        await File.WriteAllTextAsync(Path.Combine(directory, CertificateFile), keys.CertificatePem, cancellationToken);
        return true;
    }
}
