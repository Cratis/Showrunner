// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// A Chronicle that Stage Manager does not run, which an Understudy backs up all the same. It is what lets backups move to the operator before Chronicle does:
/// the Understudy reads the databases and the Vault the Chronicle already uses, and never creates or changes anything of that Chronicle.
/// </summary>
public class UnderstudyTarget
{
    /// <summary>
    /// Gets or sets the name the backups are filed under, in place of the name of a Production.
    /// </summary>
    [Required]
    [Description("The name the backups are filed under, as the first folder of every backup and as the Production in what the Understudy reports. Keep it when the Chronicle later becomes a Production of the same name.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Chronicle version, recorded in the manifests.
    /// </summary>
    [Description("The Chronicle version the backups are taken from, recorded in every manifest so a restore knows what it restores into.")]
    public string ChronicleVersion { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret holding the connection string of the Chronicle.
    /// </summary>
    [Required]
    [Description("The Secret holding the connection string of the Chronicle, under the key connectionString. It is how the backup job asks which event stores and namespaces exist.")]
    public string ChronicleConnectionSecretName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret holding the connection string of the database.
    /// </summary>
    [Required]
    [Description("The Secret holding the connection string of the MongoDB the Chronicle stores its data in, under the key connectionString.")]
    public string DatabaseConnectionSecretName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the database holding the System event store.
    /// </summary>
    [Description("The name of the database holding Chronicle's System event store. Empty uses the kernel's default, _system.")]
    public string SystemDatabaseName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the Vault the Chronicle keeps its keys in.
    /// </summary>
    [Description("The address of the Vault the Chronicle keeps its keys in, such as http://vault.infrastructure:8200. Empty means the keys travel inside the events backup. Key backups read it with the token in keys.vaultTokenSecret.")]
    public string VaultAddress { get; set; } = string.Empty;

    /// <summary>
    /// Describes the target as the Production the rest of the Understudy works from, without ever creating one in the cluster.
    /// </summary>
    /// <param name="namespace">The namespace of the Understudy.</param>
    /// <returns>The Production.</returns>
    public Production ToProduction(string @namespace) => new()
    {
        Metadata = new() { Name = Name, NamespaceProperty = @namespace },
        Spec = new()
        {
            Version = ChronicleVersion,
            Database = new() { Mode = ProductionModes.External, ConnectionSecretName = DatabaseConnectionSecretName, SystemDatabaseName = SystemDatabaseName },
            Vault = new() { Mode = string.IsNullOrWhiteSpace(VaultAddress) ? ProductionModes.None : ProductionModes.External, Address = VaultAddress }
        },
        Status = new() { ConnectionSecretName = ChronicleConnectionSecretName }
    };
}
