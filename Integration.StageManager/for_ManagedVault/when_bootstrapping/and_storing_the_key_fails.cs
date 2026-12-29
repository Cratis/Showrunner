// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// The key Vault returned is not dropped because the write of its Secret failed.
/// </summary>
public class and_storing_the_key_fails : Specification
{
    bool _stored;
    bool _unsealedAfterRestart;
    bool _printedTheKey;
    bool _printedTheRootToken;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.Development);
        await bootstrap.Prepare(deadline.Token);
        await bootstrap.SetFault("create-fails", "2", deadline.Token);
        var node = bootstrap.AddNode();
        await node.Start(deadline.Token);

        _stored = await bootstrap.WaitForSecret(bootstrap.KeysSecret, deadline.Token);
        if (!_stored)
        {
            return;
        }

        await node.RestartVault(deadline.Token);
        _unsealedAfterRestart = await bootstrap.WaitForUnsealed(node, deadline.Token);
        var key = await bootstrap.SecretValue(bootstrap.KeysSecret, "unsealKey", deadline.Token);
        var rootToken = await bootstrap.SecretValue(bootstrap.KeysSecret, "rootToken", deadline.Token);
        var output = await node.HelperOutput(deadline.Token);
        _printedTheKey = output.Contains(key!, StringComparison.Ordinal);
        _printedTheRootToken = output.Contains(rootToken!, StringComparison.Ordinal);
    }

    [Fact] void should_store_the_key() => _stored.ShouldBeTrue();
    [Fact] void should_unseal_with_the_stored_key_after_a_restart() => _unsealedAfterRestart.ShouldBeTrue();
    [Fact] void should_not_print_the_key() => _printedTheKey.ShouldBeFalse();
    [Fact] void should_not_print_the_root_token() => _printedTheRootToken.ShouldBeFalse();
}
