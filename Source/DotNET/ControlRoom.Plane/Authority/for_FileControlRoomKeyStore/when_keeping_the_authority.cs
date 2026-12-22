// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom.Host;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority.for_FileControlRoomKeyStore;

public class when_keeping_the_authority : Specification
{
    string _directory;
    FileControlRoomKeyStore _store;
    ControlRoomKeys _mine;
    ControlRoomKeys _theirs;
    bool _first;
    bool _second;
    ControlRoomKeys? _loaded;

    void Establish()
    {
        _directory = Path.Combine(Path.GetTempPath(), "control-room-" + Guid.NewGuid().ToString("N"));
        _store = new(_directory);
        using var one = ControlRoomCertificateAuthority.CreateAuthority("one", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        using var two = ControlRoomCertificateAuthority.CreateAuthority("two", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        _mine = ControlRoomKeys.From(one);
        _theirs = ControlRoomKeys.From(two);
    }

    async Task Because()
    {
        _first = await _store.TryCreate(_mine, CancellationToken.None);
        _second = await _store.TryCreate(_theirs, CancellationToken.None);
        _loaded = await _store.Load(CancellationToken.None);
    }

    void Destroy() => Directory.Delete(_directory, true);

    [Fact] void should_keep_the_first() => _first.ShouldBeTrue();
    [Fact] void should_not_replace_it_with_another() => _second.ShouldBeFalse();
    [Fact] void should_load_the_first() => _loaded!.CertificatePem.ShouldEqual(_mine.CertificatePem);
    [Fact] void should_not_show_the_key_when_printed() => _mine.ToString().ShouldNotContain("PRIVATE");
}
#endif
