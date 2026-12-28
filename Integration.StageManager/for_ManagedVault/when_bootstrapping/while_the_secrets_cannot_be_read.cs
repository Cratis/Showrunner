// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// A helper that cannot tell whether a Secret exists initializes nothing until it can.
/// </summary>
public class while_the_secrets_cannot_be_read : Specification
{
    bool _passed;
    bool _initializedWhileUnknown;
    bool _initializedAfterwards;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.Development);
        await bootstrap.Prepare(deadline.Token);
        await bootstrap.SetFault("get-fails", string.Empty, deadline.Token);
        var node = bootstrap.AddNode();
        await node.Start(deadline.Token);

        _passed = await bootstrap.WaitForPasses(deadline.Token);
        _initializedWhileUnknown = (await bootstrap.SealStatus(node, deadline.Token))!.Initialized;
        await bootstrap.ClearFault("get-fails", deadline.Token);
        _initializedAfterwards = await bootstrap.WaitForUnsealed(node, deadline.Token);
    }

    [Fact] void should_have_looked_several_times() => _passed.ShouldBeTrue();
    [Fact] void should_not_initialize_while_it_cannot_tell() => _initializedWhileUnknown.ShouldBeFalse();
    [Fact] void should_initialize_once_it_can_tell() => _initializedAfterwards.ShouldBeTrue();
}
