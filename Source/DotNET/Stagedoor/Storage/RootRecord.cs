// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Storage;

/// <summary>
/// The root of the authority: its private key, wrapped, and its certificate.
/// </summary>
/// <param name="WrappedPrivateKey">The private key, protected by the key-encryption key, as base64.</param>
/// <param name="Certificate">The root certificate, DER as base64. It holds no secret.</param>
/// <param name="NotAfter">When the root expires.</param>
public sealed record RootRecord(string WrappedPrivateKey, string Certificate, DateTimeOffset NotAfter);
