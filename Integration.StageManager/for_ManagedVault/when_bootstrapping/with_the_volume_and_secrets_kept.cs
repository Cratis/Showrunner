// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// A Vault recreated with its volume and Secrets unseals with the kept key.
/// </summary>
public class with_the_volume_and_secrets_kept : Specification
{
    bool _initialized;
    bool _unsealed;
    string? _before;
    string? _after;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.Development);
        await bootstrap.Prepare(deadline.Token);
        var node = bootstrap.AddNode();
        await node.Start(deadline.Token);
        _initialized = await bootstrap.WaitForSecret(bootstrap.ChronicleSecret, deadline.Token);
        _before = (await bootstrap.SealStatus(node, deadline.Token))?.ClusterId;

        await node.Recreate(loseData: false);
        await node.Start(deadline.Token);
        _unsealed = await bootstrap.WaitForUnsealed(node, deadline.Token);
        _after = (await bootstrap.SealStatus(node, deadline.Token))?.ClusterId;
    }

    [Fact] void should_have_initialized_the_first_time() => _initialized.ShouldBeTrue();
    [Fact] void should_come_back_unsealed() => _unsealed.ShouldBeTrue();
    [Fact] void should_be_the_same_vault() => _after.ShouldEqual(_before);
}
