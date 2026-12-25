// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using Cratis.Showrunner.Understudy.Contracts.Backups;
using Cratis.Showrunner.Watchdog.Contracts.Findings;
using Cratis.Types;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// The assemblies the operator discovers event types in when it reports: the contracts of what it reports, and nothing else.
/// </summary>
/// <remarks>
/// Discovering everything the operator process has loaded would register every event type of it, Chronicle's own included, in the
/// event store of a product, whose schemas may differ from the ones the product's Chronicle already holds. The operator only appends
/// the facts of the watchdog and of the Understudy.
/// </remarks>
public sealed class OutboxContractAssemblies : ICanProvideAssembliesForDiscovery
{
    /// <summary>
    /// Gets the single instance.
    /// </summary>
    public static readonly OutboxContractAssemblies Instance = new();

    /// <inheritdoc/>
    public IEnumerable<Assembly> Assemblies { get; } = [typeof(WatchdogStatusChanged).Assembly, typeof(UnderstudyBackupTaken).Assembly];

    /// <inheritdoc/>
    public IEnumerable<Type> DefinedTypes => Assemblies.SelectMany(assembly => assembly.DefinedTypes);

    /// <inheritdoc/>
    public void Initialize()
    {
    }
}
