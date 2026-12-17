// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Integration.given;

/// <summary>
/// Specifications that share one disposable Vault.
/// </summary>
[CollectionDefinition(Name)]
public class VaultCollection : ICollectionFixture<Vault>
{
    /// <summary>
    /// The name of the collection.
    /// </summary>
    public const string Name = "Stage Manager Vault";
}
