// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// The Chronicle client Stage Manager connects as, separate from the client applications use.
/// </summary>
public static class ChronicleOperatorClient
{
    /// <summary>
    /// The id of the client Stage Manager connects as.
    /// </summary>
    public const string ClientId = "showrunner-operator";

    /// <summary>
    /// Creates the Secret that bootstraps the operator client and holds its connection string.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <param name="clientSecret">The secret of the operator client.</param>
    /// <returns>The Secret.</returns>
    public static V1Secret Create(Production production, string clientSecret)
    {
        var names = ProductionNames.For(production);
        return ProductionMetadata.Secret(production, names.OperatorClient, "chronicle", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [ChronicleCredentials.ClientIdKey] = ClientId,
            [ChronicleCredentials.ClientSecretKey] = clientSecret,
            [ChronicleConnectionSecret.ConnectionStringKey] = ConnectionStringOf(names, clientSecret)
        });
    }

    /// <summary>
    /// Gets the name of the operator's connection Secret once its credential authenticates.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns>The Secret name, or null until the client is registered.</returns>
    public static string? ConnectionSecretNameOf(Production production) =>
        production.Status?.Conditions?.Any(condition => condition.Type == ProductionConditions.OperatorClientReady && condition.Status == "True") == true
            ? ProductionNames.For(production).OperatorClient
            : null;

    /// <summary>
    /// Composes the connection string for the operator credential and requires server certificate validation.
    /// </summary>
    /// <param name="names">The names of the Production.</param>
    /// <param name="clientSecret">The operator client secret.</param>
    /// <returns>The connection string.</returns>
    internal static string ConnectionStringOf(ProductionNames names, string clientSecret) =>
        $"{ChronicleConnectionSecret.ConnectionStringOf(names, ClientId, clientSecret)}?skipTlsValidation=false";
}
