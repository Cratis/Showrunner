// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Selects the Chronicle connection for Understudy work done in Stage Manager.
/// </summary>
public static class OperatorConnection
{
    /// <summary>
    /// Gets the connection Secret for a target Chronicle or the registered operator client of a Production.
    /// </summary>
    /// <param name="understudy">The Understudy.</param>
    /// <param name="production">The Production, if found.</param>
    /// <returns>The Secret name, or null if no connection is available.</returns>
    public static string? SecretNameOf(Understudy understudy, Production? production)
    {
        if (understudy.Spec.Target is { } target)
        {
            // Stage Manager cannot bootstrap its own client in a Chronicle it does not run.
            return string.IsNullOrEmpty(target.ChronicleConnectionSecretName) ? null : target.ChronicleConnectionSecretName;
        }

        return production is null ? null : ChronicleOperatorClient.ConnectionSecretNameOf(production);
    }
}
