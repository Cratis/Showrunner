// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Understudy.Contracts.Backups;
using Cratis.Showrunner.Watchdog.Contracts.Findings;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting.for_OutboxContractAssemblies;

public class when_discovering_event_types : Specification
{
    [Fact] void should_look_only_in_the_contracts_of_what_the_operator_reports() =>
        OutboxContractAssemblies.Instance.Assemblies.ShouldContainOnly(typeof(WatchdogStatusChanged).Assembly, typeof(UnderstudyBackupTaken).Assembly);
}
#endif
