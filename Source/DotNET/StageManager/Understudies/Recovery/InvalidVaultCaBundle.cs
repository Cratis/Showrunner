// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Keys;

/// <summary>
/// The configured Vault CA bundle does not contain the certificates needed to establish trust.
/// </summary>
/// <param name="message">The reason, without any of the bundle's content.</param>
internal sealed class InvalidVaultCaBundle(string message) : Exception(message);
