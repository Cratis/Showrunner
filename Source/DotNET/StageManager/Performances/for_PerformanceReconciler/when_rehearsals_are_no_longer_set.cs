// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_PerformanceReconciler;

public class when_rehearsals_are_no_longer_set : a_reconciliation
{
    SigningKeyState _stored;

    void Establish()
    {
        _stored = PerformanceSamples.Keys();
        _cluster.Applied.Add(SecretFactory.Create(PerformanceSamples.Performance(), "crm-signing-keys", "signing-keys", new Dictionary<string, string> { [SigningKeyState.SecretKey] = _stored.Serialize() }));
    }

    Task Because() => Reconcile();

    SigningKeyState Kept => SigningKeyState.Deserialize(System.Text.Encoding.UTF8.GetString(_cluster.AppliedOf<V1Secret>().Last(secret => secret.Metadata.Name == "crm-signing-keys").Data[SigningKeyState.SecretKey]))!;

    [Fact] void should_delete_the_shared_secret_of_the_signed_hop() => _cluster.Deleted.ShouldContain("V1Secret/crm-forwarded-identity");
    [Fact] void should_forget_the_forwarded_identity_material() => Kept.ForwardedIdentity.ShouldBeNull();
    [Fact] void should_keep_the_invitation_key() => Kept.Invitation.Current.KeyId.ShouldEqual(_stored.Invitation.Current.KeyId);
    [Fact] void should_report_no_forwarded_identity_key() => _performance.Status.SigningKeys.ForwardedIdentityKeyId.ShouldEqual(string.Empty);
    [Fact] void should_not_apply_the_shared_secret_of_the_signed_hop() => _cluster.AppliedOf<V1Secret>().Any(secret => secret.Metadata.Name == "crm-forwarded-identity").ShouldBeFalse();
}
#endif
