// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Keys;

/// <summary>
/// The TLS connection to Vault could not be verified.
/// </summary>
/// <param name="address">The Vault address; only the host and port are reported.</param>
/// <param name="reason">The reason the TLS connection failed.</param>
/// <param name="innerException">The original connection failure.</param>
internal sealed class VaultNotTrusted(Uri address, string reason, Exception innerException) : Exception(
    $"The TLS connection to the Vault at {address.Host}:{address.Port} could not be verified ({reason}). Check that the certificate names this host and that its CA is trusted by the system or given in keys.vaultCaBundle.",
    innerException);
