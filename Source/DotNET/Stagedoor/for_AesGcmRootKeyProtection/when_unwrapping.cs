// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;

namespace Cratis.Showrunner.Stagedoor.for_AesGcmRootKeyProtection;

public class when_unwrapping : Specification
{
    AesGcmRootKeyProtection _protection;
    byte[] _wrapped;

    void Establish() => _protection = new(RandomNumberGenerator.GetBytes(32));

    void Because() => _wrapped = _protection.Protect([1, 2, 3], "root");

    [Fact] void should_give_back_the_secret() => _protection.Unprotect(_wrapped, "root").ShouldEqual(new byte[] { 1, 2, 3 });
    [Fact] void should_refuse_another_purpose() => Catch.Exception(() => _protection.Unprotect(_wrapped, "identity")).ShouldBeOfExactType<AuthenticationTagMismatchException>();
    [Fact] void should_refuse_another_key() => Catch.Exception(() => new AesGcmRootKeyProtection(RandomNumberGenerator.GetBytes(32)).Unprotect(_wrapped, "root")).ShouldBeOfExactType<AuthenticationTagMismatchException>();
    [Fact] void should_refuse_a_changed_byte() => Catch.Exception(() => _protection.Unprotect([.. _wrapped.Take(_wrapped.Length - 1), (byte)(_wrapped[^1] ^ 1)], "root")).ShouldBeOfExactType<AuthenticationTagMismatchException>();
}
#endif
