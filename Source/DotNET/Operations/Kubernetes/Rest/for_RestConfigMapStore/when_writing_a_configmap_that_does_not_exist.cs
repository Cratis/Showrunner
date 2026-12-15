// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;

namespace Cratis.Showrunner.Operations.Kubernetes.Rest.for_RestConfigMapStore;

public class when_writing_a_configmap_that_does_not_exist : Specification
{
    readonly List<string> _calls = [];
    RestConfigMapStore _store = default!;

    void Establish() => _store = new RestConfigMapStore(
        new KubernetesRest(
            new HttpClient(new Handler(_calls)) { BaseAddress = new Uri("https://cluster.test") },
            () => null),
        "watchdog");

    async Task Because() => await _store.Write("state", "report", "{}", CancellationToken.None);

    [Fact] void should_patch_it_first_and_then_create_it() => _calls.ShouldEqual(
        ["PATCH /api/v1/namespaces/watchdog/configmaps/state", "POST /api/v1/namespaces/watchdog/configmaps"]);

    sealed class Handler(List<string> calls) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            calls.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            return Task.FromResult(new HttpResponseMessage(request.Method == HttpMethod.Patch ? HttpStatusCode.NotFound : HttpStatusCode.Created));
        }
    }
}
#endif
