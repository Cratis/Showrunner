// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Authority;

/// <summary>
/// Why the authority refused. It is for logs and specs; whoever asked is told one thing for every reason.
/// </summary>
public enum Refusal
{
    /// <summary>
    /// Nothing was refused.
    /// </summary>
    None = 0,

    /// <summary>
    /// The enrollment is unknown.
    /// </summary>
    UnknownEnrollment = 1,

    /// <summary>
    /// The secret does not match.
    /// </summary>
    WrongSecret = 2,

    /// <summary>
    /// The enrollment was redeemed already.
    /// </summary>
    AlreadyRedeemed = 3,

    /// <summary>
    /// The enrollment expired.
    /// </summary>
    Expired = 4,

    /// <summary>
    /// The enrollment or the environment was revoked.
    /// </summary>
    Revoked = 5,

    /// <summary>
    /// The public key is not an acceptable key.
    /// </summary>
    UnacceptableKey = 6,

    /// <summary>
    /// The presented certificate is not admitted.
    /// </summary>
    NotAdmitted = 7
}
