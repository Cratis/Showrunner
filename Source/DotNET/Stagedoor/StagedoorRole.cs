// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor;

/// <summary>
/// The roles an environment's components hold. A role is one identity of its own, so a component can be revoked or renewed apart from the others.
/// </summary>
public static class StagedoorRole
{
    /// <summary>
    /// The Chronicle kernel of the environment.
    /// </summary>
    public const string Kernel = "kernel";

    /// <summary>
    /// The Stage Manager operator of the environment.
    /// </summary>
    public const string StageManager = "stage-manager";

    /// <summary>
    /// Gets whether a role is well formed: lowercase letters, digits and dashes, so it can sit inside an identity without escaping.
    /// </summary>
    /// <param name="role">The role.</param>
    /// <returns>True when it is well formed.</returns>
    public static bool IsValid(string? role) =>
        !string.IsNullOrEmpty(role) && role.Length <= 32 && role.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
}
