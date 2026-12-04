// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.for_PrefixedObjectStorage;

public class when_using_a_prefix : Specification
{
    InMemoryObjectStorage _bucket;
    PrefixedObjectStorage _storage;
    List<string> _listed;

    void Establish()
    {
        _bucket = new();
        _bucket.Seed("elsewhere/file", [1], DateTimeOffset.UnixEpoch);
        _storage = new(_bucket, "/understudy");
    }

    async Task Because()
    {
        await _storage.PutAsync("ledger/run/manifest.json", new MemoryStream([1]), CancellationToken.None);
        _listed = [];
        await foreach (var item in _storage.ListAsync(string.Empty, CancellationToken.None))
        {
            _listed.Add(item.Key);
        }
    }

    [Fact] void should_write_under_the_prefix() => _bucket.Has("understudy/ledger/run/manifest.json").ShouldBeTrue();
    [Fact] void should_list_keys_relative_to_the_prefix() => _listed.ShouldContainOnly("ledger/run/manifest.json");
    [Fact] void should_refuse_a_key_that_climbs_out() => Catch.Exception(() => { _ = _storage.DeleteAsync("../elsewhere/file", CancellationToken.None); }).ShouldBeOfExactType<ArgumentException>();
    [Fact] void should_refuse_a_prefix_that_climbs_out() => Catch.Exception(() => new PrefixedObjectStorage(_bucket, "a/../b")).ShouldBeOfExactType<ArgumentException>();
}
#endif
