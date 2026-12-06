// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// Keeps an identity in a directory as <c>identity.pfx</c> with its password in <c>identity.pw</c>, the root as <c>root.pem</c> and <c>identity.json</c>.
/// Files are replaced one at a time through a temporary name and readable by their owner only.
/// </summary>
/// <param name="directory">The directory.</param>
public sealed class FileIdentityStore(string directory) : IIdentityStore
{
    const string PfxName = "identity.pfx";
    const string PasswordName = "identity.pw";
    const string RootName = "root.pem";
    const string MetaName = "identity.json";

    /// <inheritdoc/>
    public async Task<StoredIdentity?> Load()
    {
        var pfx = Path.Combine(directory, PfxName);
        if (!File.Exists(pfx) || !File.Exists(Path.Combine(directory, MetaName)))
        {
            return null;
        }

        var password = (await File.ReadAllTextAsync(Path.Combine(directory, PasswordName))).TrimEnd('\r', '\n');
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(pfx, password, X509KeyStorageFlags.Exportable);
        var meta = JsonSerializer.Deserialize<Meta>(await File.ReadAllTextAsync(Path.Combine(directory, MetaName)))!;
        var rootText = await File.ReadAllTextAsync(Path.Combine(directory, RootName));
        return new(certificate, Convert.FromBase64String(rootText[PemEncoding.Find(rootText).Base64Data]), meta.Endpoint, meta.Role);
    }

    /// <inheritdoc/>
    public async Task Save(StoredIdentity identity)
    {
        Directory.CreateDirectory(directory);
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        await Replace(PasswordName, Encoding.UTF8.GetBytes(password + "\n"));
        await Replace(PfxName, identity.Certificate.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, password));
        await Replace(RootName, Encoding.ASCII.GetBytes(PemEncoding.WriteString("CERTIFICATE", identity.Root) + "\n"));
        await Replace(MetaName, JsonSerializer.SerializeToUtf8Bytes(new Meta(identity.Endpoint, identity.Role)));
    }

    async Task Replace(string name, byte[] content)
    {
        var target = Path.Combine(directory, name);
        var temporary = target + ".tmp";
        await File.WriteAllBytesAsync(temporary, content);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(temporary, target, true);
    }

    sealed record Meta(string Endpoint, string Role);
}
