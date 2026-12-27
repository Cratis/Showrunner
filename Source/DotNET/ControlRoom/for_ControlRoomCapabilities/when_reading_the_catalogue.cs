// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomCapabilities;

public class when_reading_the_catalogue : Specification
{
    static readonly string[] _resources = ["Environment", "Workloads", "Pods", "Kubernetes", "Performance", "Production", "Chronicle", "MongoDB", "Understudy", "Restore and Rehearsal", "Vault", "Certificates and Ingress", "Remedies", "Watchdog", "Grants"];
    IEnumerable<string> _withoutRead;
    IEnumerable<string> _duplicates;
    IEnumerable<string> _oldOperationsWithoutCapability;

    void Because()
    {
        _withoutRead = _resources.Where(resource => !ControlRoomCapabilities.All.Any(_ => _.Resource == resource && _.Access == ControlRoomAccess.Read));
        _duplicates = ControlRoomCapabilities.All.GroupBy(_ => _.Name).Where(_ => _.Count() > 1).Select(_ => _.Key);
        _oldOperationsWithoutCapability = ControlRoomOperations.Original.Where(_ => ControlRoomCapabilities.ForOperation(_) is null);
    }

    [Fact] void should_give_every_governed_resource_a_read_capability() => _withoutRead.ShouldBeEmpty();
    [Fact] void should_name_every_capability_once() => _duplicates.ShouldBeEmpty();
    [Fact] void should_keep_every_old_operation_working() => _oldOperationsWithoutCapability.ShouldBeEmpty();
}
#endif
