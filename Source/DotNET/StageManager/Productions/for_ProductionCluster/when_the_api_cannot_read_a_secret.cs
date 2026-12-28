// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Performances;

using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionCluster;

public class when_the_api_cannot_read_a_secret : Specification
{
    [Theory]
    [InlineData(HttpStatusCode.NotFound, true)]
    [InlineData(HttpStatusCode.Forbidden, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public async Task should_only_treat_not_found_as_absent(HttpStatusCode status, bool absent)
    {
        var sensitive = GeneratedSecret.New();
        using var response = new HttpResponseMessage(status);
        var core = Substitute.For<ICoreV1Operations>();
        core.ReadNamespacedSecretWithHttpMessagesAsync("ledger-chronicle-encryption", "apps", null, null, CancellationToken.None)
            .Returns(Task.FromException<HttpOperationResponse<V1Secret>>(new HttpOperationException(sensitive) { Response = new(response, sensitive) }));
        using var api = Substitute.For<IKubernetes>();
        api.CoreV1.Returns(core);
        var client = Substitute.For<IKubernetesClient>();
        client.ApiClient.Returns(api);
        var cluster = new ProductionCluster(client, Substitute.For<IClusterResources>());
        IReadOnlyDictionary<string, byte[]>? secret = null;

        var failure = await Catch.Exception(async () => secret = await cluster.GetSecretDataAsync("apps", "ledger-chronicle-encryption", CancellationToken.None));

        if (absent)
        {
            (secret is null && failure is null).ShouldBeTrue();
        }
        else
        {
            (failure is HttpRequestException { InnerException: null } error && error.StatusCode == status && !error.ToString().Contains(sensitive, StringComparison.Ordinal)).ShouldBeTrue();
        }
    }
}
#endif
