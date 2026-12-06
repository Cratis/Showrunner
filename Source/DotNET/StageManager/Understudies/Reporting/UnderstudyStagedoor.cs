// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Reports to Cratis Direct through Stagedoor: the Understudy enrolls once with a code, then sends what happened to its backups, and the files Direct asks for, over
/// HTTPS requests it signs with an identity of its own. Direct is never the one to connect in.
/// </summary>
public class UnderstudyStagedoor
{
    /// <summary>
    /// Gets or sets the address of Stagedoor.
    /// </summary>
    [Description("The HTTPS address of Stagedoor, such as https://direct.cratis.io. It must be the host the enrollment code names.")]
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the Secret holding the enrollment code.
    /// </summary>
    [Description("The Secret that holds the enrollment code for the stage-manager role under the key 'code', until it has been redeemed. Once enrolled, the identity is kept in a Secret the operator makes, and this one can be removed.")]
    public string EnrollmentSecret { get; set; } = string.Empty;
}
