// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomPendingKeys;

public class when_keys_are_no_longer_needed : Specification
{
    DateTimeOffset _now;
    ControlRoomPendingKeys _keys;
    string _first;

    void Establish()
    {
        _now = DateTimeOffset.UtcNow;
        _keys = new();
        _first = Key("one").Key;
    }

    [Fact] void should_keep_a_key_that_is_waiting() => Key("one").Key.ShouldEqual(_first);

    [Fact] void should_forget_a_key_after_its_lifetime()
    {
        _now += ControlRoomPendingKeys.Lifetime;
        Key("one").Key.ShouldNotEqual(_first);
    }

    [Fact] void should_forget_the_oldest_when_too_many_are_waiting()
    {
        _now += TimeSpan.FromMinutes(1);
        var newer = Key("newer").Key;
        for (var i = 2; i <= ControlRoomPendingKeys.Capacity; i++)
        {
            _now += TimeSpan.FromSeconds(1);
            Key($"other {i}");
        }

        Key("newer").Key.ShouldEqual(newer);
        Key("one").Key.ShouldNotEqual(_first);
    }

    [Fact] void should_not_forget_a_newer_key_for_a_call_that_ends_late()
    {
        var (_, late) = Key("one");
        _keys.Forget("one", late);
        var (newer, _) = Key("one");
        _keys.Forget("one", late);
        Key("one").Key.ShouldEqual(newer);
    }

    (string Key, object Handle) Key(string attempt)
    {
        var (key, handle) = _keys.Get(attempt, _now);
        using (key)
        {
            return (Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), handle);
        }
    }
}
#endif
