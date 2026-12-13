// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;
using Cratis.Showrunner.StageManager.Resources;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformanceReconciler;

public class when_the_shared_secret_of_a_removed_signed_hop_cannot_be_deleted : a_reconciliation
{
    SigningKeyState _stored;

    void Establish()
    {
        _stored = PerformanceSamples.Keys();
        _cluster.Applied.Add(SecretFactory.Create(PerformanceSamples.Performance(), "crm-signing-keys", "signing-keys", new Dictionary<string, string> { [SigningKeyState.SecretKey] = _stored.Serialize() }));
        _cluster.RefusedDeletes.Add("V1Secret/crm-forwarded-identity");
        _cluster.DeploymentsReady = true;
    }

    Task Because() => Reconcile();

    SigningKeyState Kept => SigningKeyState.Deserialize(System.Text.Encoding.UTF8.GetString(_cluster.AppliedOf<V1Secret>().Last(secret => secret.Metadata.Name == "crm-signing-keys").Data[SigningKeyState.SecretKey]))!;

    IEnumerable<V1EnvVar> AuthProxyVariables => _cluster.AppliedOf<V1Deployment>().Single(deployment => deployment.Metadata.Name == "crm-authproxy").Spec.Template.Spec.Containers[0].Env;

    ResourceCondition Condition => _performance.Status.Conditions.Single(condition => condition.Type == "SignedHopRemoved");

    [Fact] void should_close_the_rehearsal_lock() => AuthProxyVariables.Any(variable => variable.Name == "Cratis__AuthProxy__Rehearsals__Selection__Enabled").ShouldBeFalse();
    [Fact] void should_keep_the_forwarded_identity_material_to_try_again() => Kept.ForwardedIdentity.Current.KeyId.ShouldEqual(_stored.ForwardedIdentity!.Current.KeyId);
    [Fact] void should_say_the_secret_was_not_deleted() => Condition.Reason.ShouldEqual("SecretNotDeleted");
    [Fact] void should_not_be_ready() => _phase.ShouldEqual(PerformancePhase.Progressing);
}
#endif
