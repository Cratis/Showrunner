// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_the_credential_of_the_rehearsal_source_is_too_short : a_preparation
{
    const string Credential = "fake-short-credential";

    protected override Performance CreatePerformance()
    {
        var performance = PerformanceSamples.Performance();
        performance.Spec.Rehearsals.SelectionSource = new() { Url = "https://direct.example.com/lock", Credential = new() { Name = "crm-rehearsal-source" } };
        return performance;
    }

    void Establish() => _cluster.SecretValues["apps/crm-rehearsal-source/credential"] = Credential;

    Task Because() => Prepare();

    [Fact] void should_be_blocked() => _status.Phase.ShouldEqual(PerformancePhase.Blocked);
    [Fact] void should_record_why() => Condition("RehearsalSelectionSource").Reason.ShouldEqual("CredentialNotUsable");
    [Fact] void should_not_put_the_credential_in_the_status() => _performance.Status.Conditions.Any(condition => condition.Message.Contains(Credential, StringComparison.Ordinal)).ShouldBeFalse();
}
#endif
