// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The outcome of redeeming an enrollment code.
/// </summary>
/// <param name="Outcome">How it went.</param>
/// <param name="Endpoint">The endpoint the credentials are for, when it was redeemed.</param>
/// <param name="CodeSpent">Whether the code itself was accepted. False when the link was found made already and the code was not what made it, so nothing in the pasted text was proven to come from the authority.</param>
public record DirectRedemptionResult(DirectRedemption Outcome, string Endpoint = "", bool CodeSpent = true);
