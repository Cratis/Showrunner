// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;
using Cratis.Showrunner.StageManager.Productions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Integration.given;

/// <summary>
/// Runs an operator-configured Vault on an isolated Docker network and restarts it with its data volume intact.
/// </summary>
internal static class ManagedVaultRestart
{
    /// <summary>
    /// The Vault image of both containers, a pinned patch of the operator's default 1.18 series.
    /// </summary>
    internal const string Image = "hashicorp/vault:1.18.5";
    internal const string LocalAddress = "http://127.0.0.1:8200";

    static readonly string[] _readSealStatus = ["wget", "-q", "-T", "5", "-O", "-", $"{LocalAddress}/v1/sys/seal-status"];

    internal static INetwork IsolatedNetwork()
    {
        var scheme = TestcontainersSettings.OS.DockerEndpointAuthConfig?.Endpoint.Scheme;
        Assert.True(
            (string.Equals(scheme, "unix", StringComparison.Ordinal) || string.Equals(scheme, "npipe", StringComparison.Ordinal)) &&
            string.IsNullOrEmpty(TestcontainersSettings.DockerHostOverride),
            "The Vault specifications require a local Docker socket without a host override.");

        // Even a broken seal configuration must not send a request to live AWS.
        return new NetworkBuilder()
            .WithLogger(NullLogger.Instance)
            .WithCreateParameterModifier(parameters => parameters.Internal = true)
            .Build();
    }

    internal static async Task<bool> RestartsUnsealed(
        INetwork network,
        ProductionVaultUnseal unseal,
        IReadOnlyDictionary<string, string> credentials,
        CancellationToken cancellationToken)
    {
        var production = new Production
        {
            Metadata = new() { Name = "restart-spec", NamespaceProperty = "specs" },
            Spec = new()
            {
                Vault = new() { Mode = ProductionModes.Managed, Managed = new() { Tier = ProductionManagedVault.Development, Unseal = unseal } }
            }
        };
        var configPath = $"/vault/config/{ManagedVault.ConfigFile}";
        var configuration = ManagedVault.Configuration(production);
        await using var data = new VolumeBuilder().WithLogger(NullLogger.Instance).Build();
        await using var managed = new ContainerBuilder(Image)
            .WithLogger(NullLogger.Instance)
            .WithNetwork(network)
            .WithEnvironment(credentials)
            .WithResourceMapping(Encoding.UTF8.GetBytes(configuration), configPath)
            .WithVolumeMount(data, "/vault/data")

            // Docker does not apply the pod's fsGroup to the data volume.
            .WithEntrypoint("/bin/sh", "-c")
            .WithCommand($"chown 100:1000 /vault/data && exec su-exec 100:1000 vault server -config={configPath}")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(_readSealStatus))
            .Build();

        await managed.StartAsync(cancellationToken);
        var initialize = await managed.ExecAsync(
            ["/bin/sh", "-c", $"unset VAULT_TOKEN; exec vault operator init -address={LocalAddress} -recovery-shares=1 -recovery-threshold=1 >/dev/null"],
            cancellationToken);
        Assert.True(initialize.ExitCode == 0L, "Managed Vault initialization failed.");
        Assert.True(await WaitForUnsealed(managed, cancellationToken), "Managed Vault did not unseal after initialization.");

        await managed.StopAsync(cancellationToken);
        await managed.StartAsync(cancellationToken);
        return await WaitForUnsealed(managed, cancellationToken);
    }

    static async Task<bool> WaitForUnsealed(IContainer managed, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        using var interval = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            // The seal-status API has no completion notification. Poll it until the initialized Vault is unsealed.
            do
            {
                var status = await managed.ExecAsync(_readSealStatus, deadline.Token);
                Assert.True(status.ExitCode == 0L, "Managed Vault seal status could not be read.");
                using var document = JsonDocument.Parse(status.Stdout);
                var seal = document.RootElement;
                if (seal.GetProperty("initialized").GetBoolean() && !seal.GetProperty("sealed").GetBoolean())
                {
                    return true;
                }
            }
            while (await interval.WaitForNextTickAsync(deadline.Token));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            return false;
        }

        return false;
    }
}
