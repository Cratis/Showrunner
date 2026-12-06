// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// Where a component keeps its identity. A kernel reads it from files; Stage Manager keeps it in a Secret.
/// </summary>
public interface IIdentityStore
{
    /// <summary>
    /// Loads the identity, or null when the component is not enrolled.
    /// </summary>
    /// <returns>The identity.</returns>
    Task<StoredIdentity?> Load();

    /// <summary>
    /// Replaces the identity, so a reader sees either the old one or the new one and never half of each.
    /// </summary>
    /// <param name="identity">The identity.</param>
    /// <returns>A task.</returns>
    Task Save(StoredIdentity identity);
}
