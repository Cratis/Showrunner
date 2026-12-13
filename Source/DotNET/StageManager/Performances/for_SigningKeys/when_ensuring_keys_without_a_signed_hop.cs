// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_SigningKeys;

public class when_ensuring_keys_without_a_signed_hop : Specification
{
    SigningKeyState _signed;
    SigningKeyState _first;
    SigningKeyState _closed;
    SigningKeyState _rotated;

    void Establish() => _signed = PerformanceSamples.Keys();

    void Because()
    {
        _first = SigningKeys.Ensure(null, 0, 1, null, PerformanceSamples.Now);
        _closed = SigningKeys.Ensure(_signed, 0, 1, null, PerformanceSamples.Now);
        _rotated = SigningKeys.Ensure(_first, 1, 1, null, PerformanceSamples.Now);
    }

    [Fact] void should_generate_no_forwarded_identity_material() => _first.ForwardedIdentity.ShouldBeNull();
    [Fact] void should_store_nothing_of_a_signed_hop() => _first.Serialize().Contains("forwardedIdentity", StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_forget_the_material_of_a_hop_that_is_no_longer_signed() => _closed.ForwardedIdentity.ShouldBeNull();
    [Fact] void should_keep_the_other_keys_of_a_hop_that_is_no_longer_signed() => _closed.Invitation.Current.KeyId.ShouldEqual(_signed.Invitation.Current.KeyId);
    [Fact] void should_generate_no_forwarded_identity_material_when_rotating() => _rotated.ForwardedIdentity.ShouldBeNull();
}
#endif
