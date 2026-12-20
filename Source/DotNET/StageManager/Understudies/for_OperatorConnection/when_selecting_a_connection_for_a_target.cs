// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_OperatorConnection;

public class when_selecting_a_connection_for_a_target : Specification
{
    [Theory]
    [InlineData("external-chronicle-connection", "external-chronicle-connection")]
    [InlineData("", null)]
    void should_use_only_the_configured_target_secret(string targetSecretName, string? expected)
    {
        var understudy = UnderstudySamples.Understudy(new() { Target = new() { ChronicleConnectionSecretName = targetSecretName } });

        OperatorConnection.SecretNameOf(understudy, null).ShouldEqual(expected);
    }
}
#endif
