// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#pragma warning disable CA1819 // A certificate is the bytes it is; the record carries it as such.

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// An identity a component holds: its key and certificate, the root it trusts and where it renews.
/// </summary>
/// <param name="Certificate">The certificate with its private key. Dispose it when done.</param>
/// <param name="Root">The root certificate, DER.</param>
/// <param name="Endpoint">The authority it renews at.</param>
/// <param name="Role">The role.</param>
public sealed record StoredIdentity(X509Certificate2 Certificate, byte[] Root, string Endpoint, string Role);
