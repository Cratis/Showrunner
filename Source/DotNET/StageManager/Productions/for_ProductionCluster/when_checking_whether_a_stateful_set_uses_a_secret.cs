// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Performances;

using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionCluster;

public class when_checking_whether_a_stateful_set_uses_a_secret : Specification
{
    [Theory]
    [InlineData("ledger-chronicle-encryption", true)]
    [InlineData("ledger-chronicle-tls", false)]
    public async Task should_look_for_the_secret_among_the_volumes(string mounted, bool used)
    {
        var statefulSet = new V1StatefulSet { Spec = new() { Template = new() { Spec = new() { Volumes = [new() { Name = "certificates", Secret = new() { SecretName = mounted } }] } } } };

        (await Uses(Task.FromResult(new HttpOperationResponse<V1StatefulSet> { Body = statefulSet }))).ShouldEqual(used);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, true)]
    [InlineData(HttpStatusCode.Forbidden, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public async Task should_only_treat_not_found_as_not_using_it(HttpStatusCode status, bool absent)
    {
        using var response = new HttpResponseMessage(status);
        var refusal = new HttpOperationException { Response = new(response, string.Empty) };
        bool? used = null;

        var failure = await Catch.Exception(async () => used = await Uses(Task.FromException<HttpOperationResponse<V1StatefulSet>>(refusal)));

        if (absent)
        {
            (used == false && failure is null).ShouldBeTrue();
        }
        else
        {
            failure.ShouldBeOfExactType<HttpOperationException>();
        }
    }

    static async Task<bool> Uses(Task<HttpOperationResponse<V1StatefulSet>> answer)
    {
        var apps = Substitute.For<IAppsV1Operations>();
        apps.ReadNamespacedStatefulSetWithHttpMessagesAsync("ledger-chronicle", "apps", null, null, CancellationToken.None).Returns(answer);
        using var api = Substitute.For<IKubernetes>();
        api.AppsV1.Returns(apps);
        var client = Substitute.For<IKubernetesClient>();
        client.ApiClient.Returns(api);
        var cluster = new ProductionCluster(client, Substitute.For<IClusterResources>());

        return await cluster.StatefulSetUsesSecretAsync("apps", "ledger-chronicle", "ledger-chronicle-encryption", CancellationToken.None);
    }
}
#endif
