// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// An empty Vault whose helper finds a Secret of an earlier Vault is left uninitialized.
/// </summary>
public class with_only_a_chronicle_secret_of_an_earlier_vault : Specification
{
    const string Earlier = "synthetic-earlier-value";

    bool _passed;
    bool _initialized;
    string? _value;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.Development);
        await bootstrap.Prepare(deadline.Token);
        await bootstrap.CreateSecret(bootstrap.ChronicleSecret, "token", Earlier, deadline.Token);
        var node = bootstrap.AddNode();
        await node.Start(deadline.Token);

        _passed = await bootstrap.WaitForPasses(deadline.Token);
        _initialized = (await bootstrap.SealStatus(node, deadline.Token))!.Initialized;
        _value = await bootstrap.SecretValue(bootstrap.ChronicleSecret, "token", deadline.Token);
    }

    [Fact] void should_have_looked_several_times() => _passed.ShouldBeTrue();
    [Fact] void should_leave_the_vault_uninitialized() => _initialized.ShouldBeFalse();
    [Fact] void should_leave_the_secret_as_it_was() => _value.ShouldEqual(Earlier);
}
