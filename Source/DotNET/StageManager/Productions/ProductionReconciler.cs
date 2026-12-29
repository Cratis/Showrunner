// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using Cratis.DependencyInjection;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Brings a Production into the cluster, or says why it cannot be. Nothing is applied until every input the Production names is in hand,
/// and Chronicle is applied only once its certificate and database connection exist.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="preparation">The preparation that gates the reconciliation.</param>
/// <param name="authentication">Verifies the operator client credential with Chronicle.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class ProductionReconciler(
    IProductionCluster cluster,
    ProductionPreparation preparation,
    IOperatorClientAuthentication authentication,
    TimeProvider time,
    ILogger<ProductionReconciler> logger)
{
    readonly ChronicleEncryptionCertificate _encryptionCertificate = new(cluster, time);

    /// <summary>
    /// Initializes a new instance of the <see cref="ProductionReconciler"/> class with the Chronicle authentication check.
    /// </summary>
    /// <param name="cluster">The cluster.</param>
    /// <param name="preparation">The preparation that gates the reconciliation.</param>
    /// <param name="time">The time provider.</param>
    /// <param name="logger">The logger.</param>
    public ProductionReconciler(IProductionCluster cluster, ProductionPreparation preparation, TimeProvider time, ILogger<ProductionReconciler> logger)
        : this(cluster, preparation, new OperatorClientAuthentication(), time, logger)
    {
    }

    /// <summary>
    /// Reconciles the Production and writes its status.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The phase the Production ended in.</returns>
    public async Task<ProductionPhase> ReconcileAsync(Production production, CancellationToken cancellationToken)
    {
        production.Status ??= new();
        var status = new ProductionStatusBuilder(production, time);
        var prepared = await preparation.PrepareAsync(production, status, cancellationToken);
        if (prepared is not null)
        {
            await ApplyAsync(production, prepared, status, cancellationToken);
        }

        status.Write();
        await cluster.UpdateStatusAsync(production, cancellationToken);
        logger.ProductionPhase(production.Metadata.NamespaceProperty, production.Metadata.Name, status.Phase);
        return status.Phase;
    }

    static (string Reason, string Message) VaultState(ProductionNames names, int nodes, int ready, bool nodesReady, bool tokenWritten)
    {
        if (!nodesReady)
        {
            return ("NotReady", $"{ready} of {nodes} node(s) of the managed Vault '{names.Vault}' are initialized, unsealed and ready.");
        }

        return tokenWritten
            ? ("Ready", $"The managed Vault '{names.Vault}' with {nodes} node(s) is unsealed and Chronicle's token is in the Secret '{names.VaultChronicleToken}'.")
            : ("WaitingForToken", $"The managed Vault '{names.Vault}' is unsealed; waiting for its helper to write Chronicle's token to the Secret '{names.VaultChronicleToken}'.");
    }

    static string BlockedByEarlierVault(ProductionNames names, string[] secrets)
    {
        var (subject, them) = secrets.Length == 1
            ? ($"the Secret '{secrets[0]}' from an earlier Vault exists", "the Secret and remove it")
            : ($"the Secrets '{string.Join("' and '", secrets)}' from an earlier Vault exist", "the Secrets and remove them");
        return $"The managed Vault '{names.Vault}' is not initialized because {subject}. Restore the volumes of that Vault, or, if its data is not needed, keep a copy of {them}.";
    }

    static bool WaitForChronicleDependencies(ProductionStatusBuilder status)
    {
        status.Set(ProductionConditions.ChronicleReady, false, "WaitingForDependencies", "Chronicle is applied once its certificate is issued and its database and its vault are ready.");
        return false;
    }

    static ChronicleCredentials? ExistingCredentials(string? clientId, string? clientSecret, string? adminPassword) =>
        clientId is not null && clientSecret is not null && adminPassword is not null ? new(clientId, clientSecret, adminPassword) : null;

    async Task ApplyAsync(Production production, PreparedProduction prepared, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = ProductionNames.For(production);

        // From here on the Production runs with this database and graph; a spec asking for others is refused.
        production.Status.Database = ProductionPreparation.DatabaseOf(production.Spec);
        production.Status.Graph = ProductionPreparation.GraphOf(production.Spec);
        production.Status.Vault = ManagedVault.ModeOf(production.Spec);
        production.Status.ChronicleAddress = ChronicleConnectionSecret.AddressOf(names);

        var (canStart, previousEncryptionCertificates) = await _encryptionCertificate.EnsureAsync(production, status, cancellationToken);
        var certificateAuthority = canStart ? await ApplyCertificatesAsync(production, names, previousEncryptionCertificates is not null, status, cancellationToken) : null;
        var credentials = await EnsureCredentialsAsync(production, names, cancellationToken);
        var operatorSecret = await EnsureOperatorClientAsync(production, names, cancellationToken);
        var databaseReady = await ApplyDatabaseAsync(production, names, status, cancellationToken);
        var graphReady = await ApplyGraphAsync(production, names, status, cancellationToken);
        var vaultReady = await ApplyVaultAsync(production, names, status, cancellationToken);

        if (certificateAuthority is not null)
        {
            await WriteConnectionAsync(production, ChronicleConnectionSecret.Create(production, credentials, certificateAuthority), status, cancellationToken);
        }
        else
        {
            status.Set(ProductionConditions.ConnectionAvailable, false, "WaitingForCertificates", "The connection Secret is written once the certificate authority is issued.");
        }

        // Chronicle cannot start without its certificate and its database connection, so it waits for both.
        var chronicleReady = certificateAuthority is not null && databaseReady && vaultReady
            ? await ApplyChronicleAsync(production, ChronicleWorkload.StatefulSet(production, prepared.Kernel, previousEncryptionCertificates), status, cancellationToken)
            : WaitForChronicleDependencies(status);

        await CheckOperatorClientAsync(names, operatorSecret, chronicleReady ? certificateAuthority : null, status, cancellationToken);

        status.Applied(chronicleReady && databaseReady && graphReady && vaultReady);
    }

    async Task WriteConnectionAsync(Production production, V1Secret secret, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = ProductionNames.For(production);
        await cluster.ApplyAsync(secret, cancellationToken);
        production.Status.ConnectionSecretName = names.Connection;
        status.Set(ProductionConditions.ConnectionAvailable, true, "Written", $"Applications connect with the Secret '{names.Connection}'.");
    }

    async Task<bool> ApplyChronicleAsync(Production production, V1StatefulSet statefulSet, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var names = ProductionNames.For(production);
        await cluster.ApplyAsync(ChronicleWorkload.Service(production), cancellationToken);
        await cluster.ApplyAsync(statefulSet, cancellationToken);
        production.Status.Version = production.Spec.Version;
        var readiness = await cluster.GetStatefulSetReadinessAsync(names.Namespace, names.Chronicle, cancellationToken);
        var chronicleReady = readiness?.IsReady ?? false;
        var ready = chronicleReady ? production.Spec.Replicas : readiness?.Ready ?? 0;
        var message = $"{ready} of {production.Spec.Replicas} replica(s) of Chronicle {production.Spec.Version} are ready.";
        status.Set(ProductionConditions.ChronicleReady, chronicleReady, chronicleReady ? "Ready" : "NotReady", message);
        return chronicleReady;
    }

    async Task<string?> ApplyCertificatesAsync(Production production, ProductionNames names, bool encryptionIsSeparate, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        if (!await EnsureTlsPasswordAsync(production, names, encryptionIsSeparate, status, cancellationToken))
        {
            return null;
        }

        // The kernel refuses to hold a federation identity without a key-encryption key outside its databases, and the connection page of an
        // application redeems a code on a production that has no federation configured yet. The key is made once and never replaced: replacing it
        // would make the identity the kernel holds unreadable.
        var federationKey = await cluster.GetSecretValueAsync(names.Namespace, names.FederationKey, ChronicleWorkload.FederationKeyKey, cancellationToken);
        if (federationKey is null)
        {
            await cluster.ApplyAsync(ProductionMetadata.Secret(production, names.FederationKey, "federation", new Dictionary<string, string> { [ChronicleWorkload.FederationKeyKey] = GeneratedSecret.NewKey() }), cancellationToken);
        }

        foreach (var resource in ProductionCertificates.Create(production))
        {
            await (resource switch
            {
                CertManagerIssuer issuer => cluster.ApplyAsync(issuer, cancellationToken),
                CertManagerCertificate certificate => cluster.ApplyAsync(certificate, cancellationToken),
                _ => Task.CompletedTask
            });
        }

        var certificateAuthority = await ReadIssuedCertificateAuthorityAsync(names, cancellationToken);
        var issued = certificateAuthority is not null;
        status.Set(
            ProductionConditions.CertificatesReady,
            issued,
            issued ? "Issued" : "NotIssued",
            issued ? $"Chronicle's certificate is in the Secret '{names.ChronicleTls}'." : $"cert-manager has not issued Chronicle's certificate into the Secret '{names.ChronicleTls}' yet.");
        return certificateAuthority;
    }

    async Task<string?> ReadIssuedCertificateAuthorityAsync(ProductionNames names, CancellationToken cancellationToken)
    {
        var tls = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleTls, cancellationToken);
        return tls?.GetValueOrDefault(ProductionCertificates.KeystoreKey) is { Length: > 0 } &&
               tls.GetValueOrDefault(ProductionCertificates.CertificateAuthorityKey) is { } ca ? Encoding.UTF8.GetString(ca) : null;
    }

    async Task<bool> EnsureTlsPasswordAsync(Production production, ProductionNames names, bool encryptionIsSeparate, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        if (await ChronicleEncryptionCertificate.ReadTlsPasswordAsync(cluster, names, cancellationToken) is not null)
        {
            return true;
        }

        var tls = await cluster.GetSecretDataAsync(names.Namespace, names.ChronicleTls, cancellationToken);
        if (tls?.GetValueOrDefault(ProductionCertificates.KeystoreKey) is not { Length: > 0 })
        {
            await cluster.TryCreateSecretAsync(ProductionMetadata.Secret(production, names.KeystorePassword, "certificates", new Dictionary<string, string> { [ProductionCertificates.KeystorePasswordKey] = GeneratedSecret.New() }), cancellationToken);
            if (await ChronicleEncryptionCertificate.ReadTlsPasswordAsync(cluster, names, cancellationToken) is not null)
            {
                return true;
            }
        }

        // Deleting a Production removes the password, while cert-manager keeps the TLS Secret.
        var remedy = encryptionIsSeparate
            ? $"Restore it, or remove the Secret '{names.ChronicleTls}' to have a new TLS certificate issued. Stored data is protected by '{names.ChronicleEncryption}', which must be kept."
            : "Restore it before retrying.";
        status.Set(ProductionConditions.CertificatesReady, false, "KeystorePasswordMissing", $"The Secret '{names.KeystorePassword}' has no keystore password. {remedy}");
        return false;
    }

    async Task<ChronicleCredentials> EnsureCredentialsAsync(Production production, ProductionNames names, CancellationToken cancellationToken)
    {
        var clientId = await cluster.GetSecretValueAsync(names.Namespace, names.Credentials, ChronicleCredentials.ClientIdKey, cancellationToken);
        var clientSecret = await cluster.GetSecretValueAsync(names.Namespace, names.Credentials, ChronicleCredentials.ClientSecretKey, cancellationToken);
        var adminPassword = await cluster.GetSecretValueAsync(names.Namespace, names.Credentials, ChronicleCredentials.AdminPasswordKey, cancellationToken);
        if (ExistingCredentials(clientId, clientSecret, adminPassword) is { } existing)
        {
            return existing;
        }

        var credentials = ChronicleCredentials.Generate();
        await cluster.ApplyAsync(ProductionMetadata.Secret(production, names.Credentials, "chronicle", credentials.ToSecretValues()), cancellationToken);
        return credentials;
    }

    async Task<string> EnsureOperatorClientAsync(Production production, ProductionNames names, CancellationToken cancellationToken)
    {
        var clientId = await cluster.GetSecretValueAsync(names.Namespace, names.OperatorClient, ChronicleCredentials.ClientIdKey, cancellationToken);
        var clientSecret = await cluster.GetSecretValueAsync(names.Namespace, names.OperatorClient, ChronicleCredentials.ClientSecretKey, cancellationToken);
        var connection = await cluster.GetSecretValueAsync(names.Namespace, names.OperatorClient, ChronicleConnectionSecret.ConnectionStringKey, cancellationToken);
        if (clientSecret is { Length: > 0 } && clientId == ChronicleOperatorClient.ClientId &&
            string.Equals(connection, ChronicleOperatorClient.ConnectionStringOf(names, clientSecret), StringComparison.Ordinal))
        {
            return clientSecret;
        }

        var secret = clientSecret is { Length: > 0 } ? clientSecret : GeneratedSecret.New();
        await cluster.ApplyAsync(ChronicleOperatorClient.Create(production, secret), cancellationToken);
        return secret;
    }

    async Task CheckOperatorClientAsync(ProductionNames names, string clientSecret, string? certificateAuthority, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        if (certificateAuthority is null)
        {
            status.Set(ProductionConditions.OperatorClientReady, false, "WaitingForChronicle", "Stage Manager connects to Chronicle once every replica runs with its client.");
            return;
        }

        var authenticated = await authentication.AuthenticatesAsync(names, clientSecret, certificateAuthority, cancellationToken);
        var message = authenticated
            ? $"Stage Manager connects to Chronicle as its own client, from the Secret '{names.OperatorClient}'."
            : $"Stage Manager could not authenticate to Chronicle with the Secret '{names.OperatorClient}'. If it was replaced, restore the registered credential.";
        status.Set(ProductionConditions.OperatorClientReady, authenticated, authenticated ? "Registered" : "AuthenticationUnverified", message);
    }

    async Task<bool> ApplyDatabaseAsync(Production production, ProductionNames names, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var database = production.Spec.Database;
        if (database.IsExternal())
        {
            status.Set(ProductionConditions.DatabaseReady, true, "External", $"Chronicle reads its {database.Kind} connection from the Secret '{database.ConnectionSecretName}'.");
            return true;
        }

        await cluster.ApplyAsync(ManagedMongoDB.Create(production), cancellationToken);
        var state = await cluster.GetMongoDBStateAsync(names.Namespace, names.MongoDB, cancellationToken);
        if (!string.Equals(state, ManagedMongoDB.ReadyState, StringComparison.Ordinal))
        {
            status.Set(ProductionConditions.DatabaseReady, false, "NotReady", $"The managed MongoDB '{names.MongoDB}' with {database.Members} member(s) is {state ?? "not reporting a state yet"}.");
            return false;
        }

        var user = await cluster.GetSecretValueAsync(names.Namespace, names.MongoDBUsers, ManagedMongoDB.UserKey, cancellationToken);
        var password = await cluster.GetSecretValueAsync(names.Namespace, names.MongoDBUsers, ManagedMongoDB.PasswordKey, cancellationToken);
        if (user is null || password is null)
        {
            status.Set(ProductionConditions.DatabaseReady, false, "UsersNotFound", $"The managed MongoDB is ready, but its users Secret '{names.MongoDBUsers}' has no database administrator yet.");
            return false;
        }

        if (database.Metrics.Enabled)
        {
            foreach (var exporter in MongoDBExporter.Create(production))
            {
                await cluster.ApplyAsync(exporter, cancellationToken);
            }
        }

        var connection = ManagedMongoDB.ConnectionString(names, user, password);
        await cluster.ApplyAsync(ProductionMetadata.Secret(production, names.MongoDBConnection, "mongodb", new Dictionary<string, string> { [ProductionSecretReference.DefaultKey] = connection }), cancellationToken);
        status.Set(ProductionConditions.DatabaseReady, true, "Ready", $"The managed MongoDB '{names.MongoDB}' with {database.Members} member(s) is ready.");
        return true;
    }

    async Task<bool> ApplyVaultAsync(Production production, ProductionNames names, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var vault = production.Spec.Vault;
        switch (vault.Mode)
        {
            case ProductionModes.Managed:
                await cluster.ApplyAsync(ManagedVault.ConfigMap(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.ServiceAccount(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.Role(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.RoleBinding(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.NodesService(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.Service(production), cancellationToken);
                await cluster.ApplyAsync(ManagedVault.StatefulSet(production), cancellationToken);
                var nodes = vault.Managed.Nodes();
                var readiness = await cluster.GetStatefulSetReadinessAsync(names.Namespace, names.Vault, cancellationToken);
                var nodesReady = readiness?.IsReady ?? false;
                var tokenWritten = nodesReady && await cluster.GetSecretValueAsync(names.Namespace, names.VaultChronicleToken, ManagedVault.TokenKey, cancellationToken) is not null;
                var state = VaultState(names, nodes, readiness?.Ready ?? 0, nodesReady, tokenWritten);
                var (reason, message) = nodesReady ? state : await CheckForEarlierVaultAsync(state, names, nodes, cancellationToken);
                status.Set(ProductionConditions.VaultReady, tokenWritten, reason, message);
                return tokenWritten;

            case ProductionModes.External:
                status.Set(ProductionConditions.VaultReady, true, "External", $"Chronicle keeps its keys in the Vault at {vault.Address} and authenticates with the Secret '{vault.TokenSecretRef?.Name}'.");
                return true;

            default:
                return true;
        }
    }

    async Task<(string Reason, string Message)> CheckForEarlierVaultAsync((string Reason, string Message) state, ProductionNames names, int nodes, CancellationToken cancellationToken) =>
        await SecretsBlockingInitializationAsync(names, nodes, cancellationToken) is { Length: > 0 } blocking
            ? ("SecretsFromEarlierVault", BlockedByEarlierVault(names, blocking))
            : state;

    /// <summary>
    /// Gets the Secrets the helper will not initialize over, when every node also says it is not initialized. A node that does not answer proves nothing.
    /// </summary>
    /// <param name="names">The names of the Production's resources.</param>
    /// <param name="nodes">The number of Vault nodes.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The names of the Secrets, or none when initialization is not blocked.</returns>
    async Task<string[]> SecretsBlockingInitializationAsync(ProductionNames names, int nodes, CancellationToken cancellationToken)
    {
        // Read the Secrets before the nodes: the helper creates them after initializing, so a first start cannot show a Secret and then an uninitialized node.
        var secrets = new List<string>();
        foreach (var name in new[] { names.VaultKeys, names.VaultChronicleToken })
        {
            if (await cluster.SecretExistsAsync(names.Namespace, name, cancellationToken))
            {
                secrets.Add(name);
            }
        }

        if (secrets.Count == 0)
        {
            return [];
        }

        var answers = await Task.WhenAll(Enumerable.Range(0, nodes).Select(node => cluster.GetVaultInitializedAsync(
            new Uri($"http://{names.Vault}-{node}.{names.VaultNodes}.{names.Namespace}.svc.cluster.local:{ManagedVault.Port}"),
            cancellationToken)));
        return Array.TrueForAll(answers, answer => answer is false) ? [.. secrets] : [];
    }

    async Task<bool> ApplyGraphAsync(Production production, ProductionNames names, ProductionStatusBuilder status, CancellationToken cancellationToken)
    {
        var graph = production.Spec.Graph;
        switch (graph.Mode)
        {
            case ProductionModes.Managed:
                var password = await cluster.GetSecretValueAsync(names.Namespace, names.Neo4j, ProductionGraph.PasswordKey, cancellationToken) ?? GeneratedSecret.New();
                await cluster.ApplyAsync(ManagedGraph.Secret(production, password), cancellationToken);
                await cluster.ApplyAsync(ManagedGraph.Service(production), cancellationToken);
                await cluster.ApplyAsync(ManagedGraph.StatefulSet(production), cancellationToken);
                var ready = (await cluster.GetStatefulSetReadinessAsync(names.Namespace, names.Neo4j, cancellationToken))?.IsReady ?? false;
                status.Set(ProductionConditions.GraphReady, ready, ready ? "Ready" : "NotReady", ready ? $"The managed Neo4j Community '{names.Neo4j}' is ready." : $"The managed Neo4j Community '{names.Neo4j}' is not ready yet.");
                return ready;

            case ProductionModes.External:
                status.Set(ProductionConditions.GraphReady, true, "External", $"Chronicle reads the {graph.Edition} graph's address and password from the Secret '{graph.CredentialsSecretName}'.");
                return true;

            default:
                status.Set(ProductionConditions.GraphReady, true, "NoGraph", "The Production has no graph; the kernel's Neo4j settings are left unset.");
                return true;
        }
    }
}
