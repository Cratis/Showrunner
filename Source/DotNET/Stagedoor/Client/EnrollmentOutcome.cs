// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Client;

/// <summary>
/// How an enrollment or a renewal ended. One answer covers every reason the authority refused.
/// </summary>
public enum EnrollmentOutcome
{
    /// <summary>
    /// The identity was issued and kept.
    /// </summary>
    Enrolled = 0,

    /// <summary>
    /// The code is not a code.
    /// </summary>
    NotACode = 1,

    /// <summary>
    /// The root the authority presented is not the one the code names. Nothing secret was sent.
    /// </summary>
    WrongRoot = 2,

    /// <summary>
    /// The authority could not be reached.
    /// </summary>
    Unreachable = 3,

    /// <summary>
    /// The authority refused.
    /// </summary>
    Refused = 4,

    /// <summary>
    /// What the authority issued is not what was asked for.
    /// </summary>
    Untrusted = 5,

    /// <summary>
    /// The component is not enrolled, so there is nothing to renew.
    /// </summary>
    NotEnrolled = 6,

    /// <summary>
    /// The identity is not yet half way through its life.
    /// </summary>
    NotDue = 7
}
