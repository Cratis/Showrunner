// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_PerformancePreparation;

public class when_the_connection_secret_holds_the_chronicle_authority : a_preparation
{
    void Establish() => _cluster.SecretValues["apps/chronicle-connection/ca.crt"] = "-----BEGIN CERTIFICATE-----";

    Task Because() => Prepare();

    [Fact] void should_note_that_the_authority_is_there() => _prepared!.Connection!.HasAuthority.ShouldBeTrue();
}
#endif
