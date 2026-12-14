// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// What reporting the roles of a product came to.
/// </summary>
public enum RoleReport
{
    /// <summary>
    /// What changed since the product last reported was reported to the operator.
    /// </summary>
    Reported = 0,

    /// <summary>
    /// The operator already has what the product declares, so nothing was reported.
    /// </summary>
    Unchanged = 1,

    /// <summary>
    /// The product declares no roles and no operations, so there is nothing to report.
    /// </summary>
    NothingDeclared = 2
}
