// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_DesiredPerformanceBuilder;

public class when_building_an_application_that_sets_its_image_retention : Specification
{
    V1Deployment _keeping_four;
    V1Deployment _saying_nothing;
    V1Deployment _asking_for_none;

    void Because()
    {
        _keeping_four = Application(4);
        _saying_nothing = Application(null);
        _asking_for_none = Application(0);
    }

    static V1Deployment Application(int? keep)
    {
        var performance = PerformanceSamples.Performance(onboarding: false, authentication: false);
        performance.Spec.ImageRetention = keep;
        var desired = DesiredPerformanceBuilder.Build(performance, new("chronicle-connection", "connectionString"), PerformanceSamples.Environment(), PerformanceSamples.Keys());
        return desired.Deployments.Single(deployment => deployment.Metadata.Name == "crm-app");
    }

    [Fact] void should_tell_the_image_retention_how_many_versions_to_keep() => _keeping_four.Metadata.Annotations[PerformanceMetadata.ImageRetentionAnnotation].ShouldEqual("4");
    [Fact] void should_leave_the_choice_to_the_cluster_when_it_says_nothing() => (_saying_nothing.Metadata.Annotations?.ContainsKey(PerformanceMetadata.ImageRetentionAnnotation) ?? false).ShouldBeFalse();
    [Fact] void should_ignore_a_number_that_keeps_nothing() => (_asking_for_none.Metadata.Annotations?.ContainsKey(PerformanceMetadata.ImageRetentionAnnotation) ?? false).ShouldBeFalse();
}
#endif
