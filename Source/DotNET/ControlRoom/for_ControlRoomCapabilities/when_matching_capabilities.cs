// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomCapabilities;

public class when_matching_capabilities : Specification
{
    bool _exact;
    bool _glob;
    bool _globOfAnotherFamily;
    bool _all;
    bool _targetPrefix;
    bool _targetOutside;
    bool _writes;
    bool _globWrites;
    bool _readGlobWrites;
    bool _unknownWrites;
    ControlRoomCapability _forOldOperation;

    void Because()
    {
        _exact = ControlRoomCapabilities.Matches("pods.logs", "pods.logs");
        _glob = ControlRoomCapabilities.Matches("chronicle.*", "chronicle.write");
        _globOfAnotherFamily = ControlRoomCapabilities.Matches("chronicle.*", "mongo.write");
        _all = ControlRoomCapabilities.Matches("*", "vault.unseal");
        _targetPrefix = ControlRoomCapabilities.TargetMatches("shop/*", "shop/web");
        _targetOutside = ControlRoomCapabilities.TargetMatches("shop/*", "other/web");
        _writes = ControlRoomCapabilities.IsWrite("k8s.restart");
        _globWrites = ControlRoomCapabilities.IsWrite("chronicle.*");
        _readGlobWrites = ControlRoomCapabilities.IsWrite("env.*");
        _unknownWrites = ControlRoomCapabilities.IsWrite("something.new");
        _forOldOperation = ControlRoomCapabilities.ForOperation(ControlRoomOperations.RestartDeployment);
    }

    [Fact] void should_match_an_exact_name() => _exact.ShouldBeTrue();
    [Fact] void should_match_a_family_by_glob() => _glob.ShouldBeTrue();
    [Fact] void should_not_match_another_family() => _globOfAnotherFamily.ShouldBeFalse();
    [Fact] void should_match_everything_with_a_star() => _all.ShouldBeTrue();
    [Fact] void should_match_a_target_under_a_prefix() => _targetPrefix.ShouldBeTrue();
    [Fact] void should_not_match_a_target_outside_the_prefix() => _targetOutside.ShouldBeFalse();
    [Fact] void should_know_a_write() => _writes.ShouldBeTrue();
    [Fact] void should_treat_a_glob_as_writing_when_it_covers_a_write() => _globWrites.ShouldBeTrue();
    [Fact] void should_treat_a_glob_of_reads_as_reading() => _readGlobWrites.ShouldBeFalse();
    [Fact] void should_treat_what_it_does_not_know_as_a_write() => _unknownWrites.ShouldBeTrue();
    [Fact] void should_map_an_old_operation_to_its_capability() => _forOldOperation.Name.ShouldEqual("k8s.restart");
}
#endif
