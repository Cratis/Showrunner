// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomPendingKeys;

public class when_keys_are_no_longer_needed : Specification
{
    static readonly DateTimeOffset _start = DateTimeOffset.UtcNow;
    bool _waitingIsKept;
    bool _expiredIsKept;
    bool _oldestIsKept;
    bool _newerIsKept;
    bool _newerIsKeptAfterLateCall;

    void Because()
    {
        var waiting = new ControlRoomPendingKeys();
        var first = Key(waiting, "one", _start).Key;
        _waitingIsKept = Key(waiting, "one", _start + ControlRoomPendingKeys.Lifetime - TimeSpan.FromSeconds(1)).Key == first;
        _expiredIsKept = Key(waiting, "one", _start + ControlRoomPendingKeys.Lifetime).Key == first;

        var full = new ControlRoomPendingKeys();
        var oldest = Key(full, "one", _start).Key;
        var newer = Key(full, "newer", _start.AddMinutes(1)).Key;
        for (var i = 2; i <= ControlRoomPendingKeys.Capacity; i++)
        {
            Key(full, $"other {i}", _start.AddMinutes(1).AddSeconds(i));
        }

        var later = _start.AddHours(1);
        _newerIsKept = Key(full, "newer", later).Key == newer;
        _oldestIsKept = Key(full, "one", later).Key == oldest;

        var replaced = new ControlRoomPendingKeys();
        var late = Key(replaced, "one", _start).Handle;
        replaced.Forget("one", late);
        var replacement = Key(replaced, "one", _start).Key;
        replaced.Forget("one", late);
        _newerIsKeptAfterLateCall = Key(replaced, "one", _start).Key == replacement;
    }

    [Fact] void should_keep_a_key_that_is_waiting() => _waitingIsKept.ShouldBeTrue();
    [Fact] void should_forget_a_key_after_its_lifetime() => _expiredIsKept.ShouldBeFalse();
    [Fact] void should_forget_the_oldest_when_too_many_are_waiting() => _oldestIsKept.ShouldBeFalse();
    [Fact] void should_keep_the_newer_when_too_many_are_waiting() => _newerIsKept.ShouldBeTrue();
    [Fact] void should_not_forget_a_newer_key_for_a_call_that_ends_late() => _newerIsKeptAfterLateCall.ShouldBeTrue();

    static (string Key, object Handle) Key(ControlRoomPendingKeys keys, string attempt, DateTimeOffset now)
    {
        var (key, handle) = keys.Get(attempt, now);
        using (key)
        {
            return (Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), handle);
        }
    }
}
#endif
