// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.StageManager.Performances;

using k8s.Autorest;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionCluster;

public class when_the_api_refuses_to_create_a_secret : Specification
{
    [Theory]
    [InlineData(HttpStatusCode.Conflict, true)]
    [InlineData(HttpStatusCode.Forbidden, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public async Task should_only_treat_conflict_as_already_created(HttpStatusCode status, bool conflict)
    {
        var sensitive = GeneratedSecret.New();
        using var response = new HttpResponseMessage(status);
        var secret = new V1Secret { Metadata = new() { Name = "ledger-chronicle-encryption", NamespaceProperty = "apps" } };
        var client = Substitute.For<IKubernetesClient>();
        client.CreateAsync(secret, CancellationToken.None)
            .Returns(Task.FromException<V1Secret>(new HttpOperationException(sensitive) { Response = new(response, sensitive) }));
        var cluster = new ProductionCluster(client, Substitute.For<IClusterResources>());
        bool? created = null;

        var failure = await Catch.Exception(async () => created = await cluster.TryCreateSecretAsync(secret, CancellationToken.None));

        if (conflict)
        {
            (created == false && failure is null).ShouldBeTrue();
        }
        else
        {
            (failure is HttpRequestException { InnerException: null } error && error.StatusCode == status && !error.ToString().Contains(sensitive, StringComparison.Ordinal)).ShouldBeTrue();
        }
    }
}
#endif
