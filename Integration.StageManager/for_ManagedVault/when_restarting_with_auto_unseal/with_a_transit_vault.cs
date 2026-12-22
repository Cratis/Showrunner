// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_restarting_with_auto_unseal;

/// <summary>
/// A managed Vault sealed by a second Vault's transit key needs no manual unseal after restarting.
/// </summary>
public class with_a_transit_vault : Specification
{
    bool _unsealed;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var network = ManagedVaultRestart.IsolatedNetwork();
        var token = RandomNumberGenerator.GetHexString(32);
        await using var transit = new ContainerBuilder(ManagedVaultRestart.Image)
            .WithLogger(NullLogger.Instance)
            .WithNetwork(network)
            .WithNetworkAliases("transit-vault")
            .WithEnvironment("VAULT_DEV_ROOT_TOKEN_ID", token)
            .WithEnvironment("VAULT_TOKEN", token)
            .WithEnvironment("VAULT_ADDR", ManagedVaultRestart.LocalAddress)

            // The dev server prints its root token unless its startup output is discarded.
            .WithEntrypoint("/bin/sh", "-c")
            .WithCommand("exec vault server -dev -dev-no-store-token -dev-listen-address=0.0.0.0:8200 >/dev/null 2>&1")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("wget", "-q", "-T", "5", "-O", "/dev/null", $"{ManagedVaultRestart.LocalAddress}/v1/sys/health"))
            .Build();

        await transit.StartAsync(deadline.Token);
        var mount = await transit.ExecAsync(["vault", "secrets", "enable", "transit"], deadline.Token);
        Assert.True(mount.ExitCode == 0L, "The transit secrets engine could not be enabled.");
        var key = await transit.ExecAsync(["vault", "write", "-f", "transit/keys/unseal"], deadline.Token);
        Assert.True(key.ExitCode == 0L, "The transit key could not be created.");

        var unseal = new ProductionVaultUnseal
        {
            Mode = ProductionVaultUnseal.TransitVault,
            Transit = new() { Address = "http://transit-vault:8200", KeyName = "unseal", TokenSecretRef = new() { Name = "transit-token" } }
        };
        _unsealed = await ManagedVaultRestart.RestartsUnsealed(network, unseal, new Dictionary<string, string> { ["VAULT_TOKEN"] = token }, deadline.Token);
    }

    [Fact] void should_come_back_unsealed() => _unsealed.ShouldBeTrue();
}
