// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#pragma warning disable CA1819 // A certificate is the bytes it is; the record carries it as such.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// What an enrollment or a renewal yields.
/// </summary>
/// <param name="Certificate">The issued certificate, DER.</param>
/// <param name="Root">The root certificate, DER.</param>
/// <param name="NotBefore">When the certificate starts.</param>
/// <param name="NotAfter">When the certificate ends.</param>
public sealed record IssuedIdentity(byte[] Certificate, byte[] Root, DateTimeOffset NotBefore, DateTimeOffset NotAfter);
