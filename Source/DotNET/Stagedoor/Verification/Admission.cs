// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Verification;

/// <summary>
/// The verdict on a presented certificate.
/// </summary>
/// <param name="Admitted">Whether it is admitted.</param>
/// <param name="Identity">Who it names, when admitted.</param>
/// <param name="Reason">Why it was not admitted. For logs; the peer is told nothing.</param>
public sealed record Admission(bool Admitted, StagedoorIdentity? Identity, string Reason)
{
    /// <summary>
    /// Makes a refusal.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <returns>The admission.</returns>
    internal static Admission Refused(string reason) => new(false, null, reason);
}
