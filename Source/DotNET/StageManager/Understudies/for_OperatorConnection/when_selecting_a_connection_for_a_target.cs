// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_OperatorConnection;

public class when_selecting_a_connection_for_a_target : Specification
{
    [Fact]
    async Task should_use_the_target_connection_without_changing_its_tls_settings()
    {
        const string secret = "external-chronicle-connection";
        const string connection = "chronicle://external?skipTlsValidation=true";
        var cluster = new FakeUnderstudyCluster();
        cluster.AddSecret(secret, ProductionSecretReference.DefaultKey, connection);
        var understudy = UnderstudySamples.Understudy(new() { Target = new() { ChronicleConnectionSecretName = secret } });

        using var selected = await OperatorConnection.ReadAsync(understudy, null, cluster, CancellationToken.None);

        selected!.ConnectionString.ShouldEqual(connection);
    }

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
