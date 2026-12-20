// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions;
using Cratis.Showrunner.StageManager.Resources;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_OperatorConnection;

public class when_selecting_a_connection_for_a_production : Specification
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("False", null)]
    [InlineData("True", "ledger-chronicle-operator")]
    void should_use_only_the_ready_operator_clients_secret(string? readiness, string? expected)
    {
        var understudy = UnderstudySamples.Understudy(UnderstudySamples.Spec());
        var production = UnderstudySamples.Production();
        production.Status.Conditions = readiness is null ? [] : [new ResourceCondition { Type = ProductionConditions.OperatorClientReady, Status = readiness }];

        OperatorConnection.SecretNameOf(understudy, production).ShouldEqual(expected);
    }
}
#endif
