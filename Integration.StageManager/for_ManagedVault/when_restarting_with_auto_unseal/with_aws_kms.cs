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
/// A managed Vault sealed by an AWS KMS key in LocalStack needs no manual unseal after restarting.
/// </summary>
public class with_aws_kms : Specification
{
    bool _unsealed;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var network = ManagedVaultRestart.IsolatedNetwork();
        var credentials = new Dictionary<string, string>
        {
            ["AWS_ACCESS_KEY_ID"] = $"local{RandomNumberGenerator.GetHexString(15)}",
            ["AWS_SECRET_ACCESS_KEY"] = RandomNumberGenerator.GetHexString(40)
        };
        await using var kms = new ContainerBuilder("localstack/localstack:4.7.0")
            .WithLogger(NullLogger.Instance)
            .WithNetwork(network)
            .WithNetworkAliases("kms")
            .WithEnvironment(credentials)
            .WithEnvironment("AWS_DEFAULT_REGION", "us-east-1")
            .WithEnvironment("AWS_PAGER", string.Empty)
            .WithEnvironment("SERVICES", "kms")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(Aws("list-keys")))
            .Build();

        await kms.StartAsync(deadline.Token);
        var key = await kms.ExecAsync(Aws("create-key", "--query", "KeyMetadata.KeyId", "--output", "text"), deadline.Token);
        Assert.True(key.ExitCode == 0L && Guid.TryParse(key.Stdout.Trim(), out _), "LocalStack did not create a KMS key.");

        var unseal = new ProductionVaultUnseal
        {
            Mode = ProductionVaultUnseal.CloudKeyService,
            Cloud = new()
            {
                Provider = VaultCloudProviders.Aws,
                Settings = new Dictionary<string, string> { ["region"] = "us-east-1", ["kmsKeyId"] = key.Stdout.Trim(), ["endpoint"] = "http://kms:4566" },
                CredentialsSecretName = "kms-credentials"
            }
        };
        _unsealed = await ManagedVaultRestart.RestartsUnsealed(network, unseal, credentials, deadline.Token);
    }

    [Fact] void should_come_back_unsealed() => _unsealed.ShouldBeTrue();

    static string[] Aws(params string[] command) =>
        ["aws", "--endpoint-url", "http://127.0.0.1:4566", "--cli-connect-timeout", "2", "--cli-read-timeout", "5", "kms", .. command];
}
