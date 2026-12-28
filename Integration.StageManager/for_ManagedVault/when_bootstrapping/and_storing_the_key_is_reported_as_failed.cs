// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// A write that stored the Secret but reported failure is recognized by reading the key back.
/// </summary>
public class and_storing_the_key_is_reported_as_failed : Specification
{
    bool _finished;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.Development);
        await bootstrap.Prepare(deadline.Token);
        await bootstrap.SetFault("create-lies", string.Empty, deadline.Token);
        var node = bootstrap.AddNode();
        await node.Start(deadline.Token);

        _finished = await bootstrap.WaitForSecret(bootstrap.ChronicleSecret, deadline.Token);
    }

    [Fact] void should_go_on_to_write_the_token_of_chronicle() => _finished.ShouldBeTrue();
}
