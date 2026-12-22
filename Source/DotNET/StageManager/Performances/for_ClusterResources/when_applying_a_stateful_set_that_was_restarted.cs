// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.for_ClusterResources.given;

namespace Cratis.Showrunner.StageManager.Performances.for_ClusterResources;

public class when_applying_a_stateful_set_that_was_restarted : a_kubernetes_client
{
    const string RestartedAt = "kubectl.kubernetes.io/restartedAt";

    IDictionary<string, string> _annotations;

    void Establish()
    {
        var existing = StatefulSet(new() { [RestartedAt] = "2026-12-22T09:00:00Z", ["declared"] = "before", ["no-longer-declared"] = "value" });
        existing.Metadata.ResourceVersion = "7";
        _client.GetAsync<V1StatefulSet>("crm-app", "apps", Arg.Any<CancellationToken>()).Returns(existing);
        _client.UpdateAsync(Arg.Do<V1StatefulSet>(statefulSet => _annotations = statefulSet.Spec.Template.Metadata.Annotations), Arg.Any<CancellationToken>()).Returns(call => call.Arg<V1StatefulSet>());
    }

    Task Because() => _resources.ApplyAsync(StatefulSet(new() { ["declared"] = "now" }), CancellationToken.None);

    [Fact] void should_keep_the_time_of_the_restart() => _annotations[RestartedAt].ShouldEqual("2026-12-22T09:00:00Z");
    [Fact] void should_write_the_declared_annotations() => _annotations["declared"].ShouldEqual("now");
    [Fact] void should_remove_an_annotation_that_is_no_longer_declared() => _annotations.ContainsKey("no-longer-declared").ShouldBeFalse();

    static V1StatefulSet StatefulSet(Dictionary<string, string> annotations) => new()
    {
        Metadata = new() { Name = "crm-app", NamespaceProperty = "apps" },
        Spec = new() { Template = new() { Metadata = new() { Annotations = annotations } } }
    };
}
#endif
