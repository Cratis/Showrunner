// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// What a <see cref="Production"/> runs: Chronicle, its database, its optional graph and the named sinks of its applications.
/// </summary>
public class ProductionSpec
{
    /// <summary>
    /// Gets or sets the Chronicle version, as an image tag.
    /// </summary>
    [Required]
    [Description("The Chronicle version, as a tag of the cratis/chronicle production image, such as 19.148.0. Changing it rolls Chronicle.")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of Chronicle replicas.
    /// </summary>
    [Description("The number of Chronicle replicas. Above one, they form one Orleans cluster through the database.")]
    public int Replicas { get; set; } = 1;

    /// <summary>
    /// Gets or sets the maximum age in days of data and key backups taken by any Understudy of this Production.
    /// </summary>
    [Description("The longest any backup an Understudy takes of this Production is kept, in days, for data and keys. It caps each Understudy's maxAgeDays and the expiry rule on its buckets, and never lengthens them. Unset leaves each Understudy's own maxAgeDays.")]
    [RangeMinimum(1)]
    public int? BackupMaxAgeDays { get; set; }

    /// <summary>
    /// Gets or sets how Chronicle's database is provided.
    /// </summary>
    [Description("How Chronicle's database is provided.")]
    public ProductionDatabase Database { get; set; } = new();

    /// <summary>
    /// Gets or sets how Chronicle's keys are stored.
    /// </summary>
    [Description("How Chronicle's keys are stored: None (in its database), Managed (a Vault Stage Manager runs) or External.")]
    public ProductionVault Vault { get; set; } = new();

    /// <summary>
    /// Gets or sets how Chronicle takes part in federation.
    /// </summary>
    [Description("How Chronicle takes part in federation: a listener, the authority customers enroll with, or dialing out to an authority, which makes this Production the sending side of a one-way link.")]
    public ProductionFederation Federation { get; set; } = new();

    /// <summary>
    /// Gets or sets the Neo4j graph of the Production.
    /// </summary>
    [Description("The Neo4j graph graph projections land in: None, Managed or External.")]
    public ProductionGraph Graph { get; set; } = new();

    /// <summary>
    /// Gets or sets where the pods of the Production may run.
    /// </summary>
    [Description("Where the pods of the Production run: the node labels they must match and the taints they tolerate. Off by default.")]
    public ProductionScheduling Scheduling { get; set; } = new();

    /// <summary>
    /// Gets or sets the compute resources of the Chronicle container.
    /// </summary>
    [Description("The compute resources of the Chronicle container. Unset reserves nothing.")]
    public ProductionResources Resources { get; set; } = new();

    /// <summary>
    /// Gets or sets the named sinks applications store read models and graphs in.
    /// </summary>
    [Description("The named sinks applications store read models and graphs in, and the defaults for those that name none.")]
    public ProductionSinks Sinks { get; set; } = new();

    /// <summary>
    /// Caps the Understudy's backup age when the Production sets a positive maximum.
    /// </summary>
    /// <param name="days">The maximum age set by the Understudy, in days.</param>
    /// <returns>The effective maximum age, unchanged if the Production maximum is unset or invalid.</returns>
    public int CapBackupAge(int days) => BackupMaxAgeDays is int cap && cap > 0 ? Math.Min(cap, days) : days;
}
