// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.for_ClusterResources.given;

namespace Cratis.Showrunner.StageManager.Performances.for_ClusterResources;

public class when_applying_an_ingress_whose_annotation_was_removed_from_the_spec : a_kubernetes_client
{
    V1Ingress _updated;

    void Establish()
    {
        var existing = new V1Ingress
        {
            Metadata = new()
            {
                Name = "crm",
                NamespaceProperty = "apps",
                ResourceVersion = "7",
                Annotations = new Dictionary<string, string> { ["nginx.ingress.kubernetes.io/proxy-read-timeout"] = "3600" }
            }
        };
        _client.GetAsync<V1Ingress>("crm", "apps", Arg.Any<CancellationToken>()).Returns(existing);
        _client.UpdateAsync(Arg.Do<V1Ingress>(ingress => _updated = ingress), Arg.Any<CancellationToken>()).Returns(call => call.Arg<V1Ingress>());
    }

    Task Because() => _resources.ApplyAsync(new V1Ingress { Metadata = new() { Name = "crm", NamespaceProperty = "apps" } }, CancellationToken.None);

    [Fact] void should_remove_the_annotation() => _updated.Metadata.Annotations.ShouldBeNull();
}
#endif
