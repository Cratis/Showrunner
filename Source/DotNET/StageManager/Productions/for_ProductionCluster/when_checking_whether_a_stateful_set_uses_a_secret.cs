// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Performances;

using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionCluster;

public class when_checking_whether_a_stateful_set_uses_a_secret : Specification
{
    IAppsV1Operations _apps;
    ProductionCluster _cluster;

    void Establish()
    {
        _apps = Substitute.For<IAppsV1Operations>();
        var api = Substitute.For<IKubernetes>();
        api.AppsV1.Returns(_apps);
        var client = Substitute.For<IKubernetesClient>();
        client.ApiClient.Returns(api);
        _cluster = new(client, Substitute.For<IClusterResources>());
    }

    [Theory]
    [InlineData("ledger-chronicle-encryption", true)]
    [InlineData("ledger-chronicle-tls", false)]
    public async Task should_look_for_the_secret_among_the_volumes(string mounted, bool used)
    {
        var statefulSet = new V1StatefulSet { Spec = new() { Template = new() { Spec = new() { Volumes = [new() { Name = "certificates", Secret = new() { SecretName = mounted } }] } } } };
        Read().Returns(Task.FromResult(new HttpOperationResponse<V1StatefulSet> { Body = statefulSet }));

        (await Uses()).ShouldEqual(used);
    }

    [Fact] async Task should_treat_an_absent_stateful_set_as_not_using_it()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound);
        Refuse(response);

        (await Uses()).ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task should_not_treat_another_refusal_as_not_using_it(HttpStatusCode status)
    {
        using var response = new HttpResponseMessage(status);
        Refuse(response);

        (await Catch.Exception(Uses)).ShouldBeOfExactType<HttpOperationException>();
    }

    void Refuse(HttpResponseMessage response) => Read()
        .Returns(Task.FromException<HttpOperationResponse<V1StatefulSet>>(new HttpOperationException { Response = new(response, string.Empty) }));

    Task<HttpOperationResponse<V1StatefulSet>> Read() =>
        _apps.ReadNamespacedStatefulSetWithHttpMessagesAsync("ledger-chronicle", "apps", null, null, CancellationToken.None);

    Task<bool> Uses() => _cluster.StatefulSetUsesSecretAsync("apps", "ledger-chronicle", "ledger-chronicle-encryption", CancellationToken.None);
}
#endif
