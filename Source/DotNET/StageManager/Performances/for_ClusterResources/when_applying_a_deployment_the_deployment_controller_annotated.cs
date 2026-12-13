// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.for_ClusterResources.given;

namespace Cratis.Showrunner.StageManager.Performances.for_ClusterResources;

public class when_applying_a_deployment_the_deployment_controller_annotated : a_kubernetes_client
{
    V1Deployment _updated;

    void Establish()
    {
        var existing = new V1Deployment
        {
            Metadata = new()
            {
                Name = "crm-app",
                NamespaceProperty = "apps",
                ResourceVersion = "7",
                Annotations = new Dictionary<string, string> { ["deployment.kubernetes.io/revision"] = "2" }
            }
        };
        _client.GetAsync<V1Deployment>("crm-app", "apps", Arg.Any<CancellationToken>()).Returns(existing);
        _client.UpdateAsync(Arg.Do<V1Deployment>(deployment => _updated = deployment), Arg.Any<CancellationToken>()).Returns(call => call.Arg<V1Deployment>());
    }

    Task Because() => _resources.ApplyAsync(new V1Deployment { Metadata = new() { Name = "crm-app", NamespaceProperty = "apps" } }, CancellationToken.None);

    [Fact] void should_keep_the_revision_the_deployment_controller_recorded() => _updated.Metadata.Annotations["deployment.kubernetes.io/revision"].ShouldEqual("2");
}
#endif
