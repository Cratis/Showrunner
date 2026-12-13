// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.StageManager.Performances.for_ClusterResources.given;

/// <summary>
/// Cluster resources over a substituted Kubernetes client.
/// </summary>
public abstract class a_kubernetes_client : Specification
{
    protected IKubernetesClient _client;
    protected ClusterResources _resources;

    void Establish()
    {
        _client = Substitute.For<IKubernetesClient>();
        _resources = new(_client);
    }
}
#endif
