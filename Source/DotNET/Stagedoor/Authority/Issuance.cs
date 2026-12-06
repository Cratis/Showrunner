// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// The answer to a redemption or a renewal.
/// </summary>
/// <param name="Identity">The identity, or null when refused.</param>
/// <param name="Refusal">Why it was refused.</param>
public sealed record Issuance(IssuedIdentity? Identity, Refusal Refusal);
