// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Integration.given;
using Cratis.Showrunner.StageManager.Productions;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault.when_bootstrapping;

/// <summary>
/// The first node of three that lost its data waits for its peers and rejoins them, instead of initializing a Vault of its own.
/// </summary>
public class and_the_first_node_lost_its_volume : Specification
{
    const string Marker = "synthetic-marker";

    bool _formed;
    bool _passed;
    bool _initializedAlone;
    bool _rejoined;
    string? _clusterBefore;
    string? _clusterAfter;
    string[] _peersBefore = [];
    string[] _peersAfter = [];
    bool _markerReadable;

    async Task Because()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var bootstrap = new ManagedVaultBootstrap(ProductionManagedVault.ProductionTier);
        await bootstrap.Prepare(deadline.Token);
        ManagedVaultBootstrap.Node[] nodes = [bootstrap.AddNode(), bootstrap.AddNode(), bootstrap.AddNode()];
        await Task.WhenAll(nodes.Select(node => node.Start(deadline.Token)));

        // Until the peers vote, the first node is the whole quorum, and losing it would lose the Vault.
        _formed = await bootstrap.WaitForSecret(bootstrap.ChronicleSecret, deadline.Token) &&
            await ManagedVaultBootstrap.WaitFor(async () => (await bootstrap.RaftVoters(nodes[0], deadline.Token)).Length == 3, deadline.Token);
        foreach (var node in nodes)
        {
            _formed = _formed && await bootstrap.WaitForUnsealed(node, deadline.Token);
        }

        if (!_formed)
        {
            return;
        }

        _clusterBefore = (await bootstrap.SealStatus(nodes[0], deadline.Token))?.ClusterId;
        _peersBefore = await bootstrap.RaftVoters(nodes[0], deadline.Token);
        var markerWriteResponse = await bootstrap.AsRoot(nodes[0], "POST", "secret/data/marker", $$$"""{"data":{"value":"{{{Marker}}}"}}""", deadline.Token);
        markerWriteResponse.ShouldNotBeNull();

        foreach (var node in nodes)
        {
            await node.Stop(deadline.Token);
        }

        await nodes[0].Recreate(loseData: true);
        await bootstrap.ForgetCalls(deadline.Token);
        await nodes[0].Start(deadline.Token);
        _passed = await bootstrap.WaitForPasses(deadline.Token);
        _initializedAlone = (await bootstrap.SealStatus(nodes[0], deadline.Token))!.Initialized;

        await Task.WhenAll(nodes[1].Start(deadline.Token), nodes[2].Start(deadline.Token));
        _rejoined = await bootstrap.WaitForUnsealed(nodes[0], deadline.Token);
        _clusterAfter = (await bootstrap.SealStatus(nodes[0], deadline.Token))?.ClusterId;
        _peersAfter = await bootstrap.RaftVoters(nodes[0], deadline.Token);
        _markerReadable = await ManagedVaultBootstrap.WaitFor(
            async () => (await bootstrap.AsRoot(nodes[0], "GET", "secret/data/marker", string.Empty, deadline.Token))?.Contains(Marker, StringComparison.Ordinal) ?? false,
            deadline.Token);
    }

    [Fact] void should_have_formed_a_cluster_first() => _formed.ShouldBeTrue();
    [Fact] void should_have_looked_several_times_while_alone() => _passed.ShouldBeTrue();
    [Fact] void should_not_initialize_while_alone() => _initializedAlone.ShouldBeFalse();
    [Fact] void should_rejoin_once_its_peers_are_back() => _rejoined.ShouldBeTrue();
    [Fact] void should_be_part_of_the_same_vault() => _clusterAfter.ShouldEqual(_clusterBefore);
    [Fact] void should_keep_the_same_peers() => _peersAfter.ShouldEqual(_peersBefore);
    [Fact] void should_read_what_was_written_before() => _markerReadable.ShouldBeTrue();
}
