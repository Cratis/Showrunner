// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Productions.for_ChronicleEncryptionCertificate;

public class when_checking_which_certificate_a_version_uses : Specification
{
    [Theory]
    [InlineData("16.33.1")]
    [InlineData("16.33.1-development")]
    [InlineData("16.33.1@sha256:0123456789abcdef")]
    [InlineData("16.33.1-development@sha256:0123456789abcdef")]
    [InlineData("16.33")]
    public void should_keep_the_tls_keystore_before_16_34(string version) => ChronicleEncryptionCertificate.UsesTlsKeystore(version).ShouldBeTrue();

    [Theory]
    [InlineData("16.34.0")]
    [InlineData("16.34.0-development")]
    [InlineData("16.34")]
    [InlineData("19.263.1-development@sha256:0123456789abcdef")]
    [InlineData("latest")]
    public void should_use_a_certificate_of_its_own_from_16_34(string version) => ChronicleEncryptionCertificate.UsesTlsKeystore(version).ShouldBeFalse();
}
#endif
