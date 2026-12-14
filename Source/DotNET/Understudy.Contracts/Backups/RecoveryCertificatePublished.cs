// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Understudy.Contracts.Backups;

/// <summary>
/// The operator holds the recovery key of an environment, and this is its public certificate. The Understudy encrypts the keys it backs up to it.
/// </summary>
/// <remarks>
/// Only the public certificate crosses the link. The private key stays where it was made.
/// </remarks>
/// <param name="Production">The Production whose key backups are encrypted to the certificate.</param>
/// <param name="Certificate">The certificate, as PEM.</param>
[EventType]
[Public]
[Audience]
public record RecoveryCertificatePublished(ProductionName Production, string Certificate);
