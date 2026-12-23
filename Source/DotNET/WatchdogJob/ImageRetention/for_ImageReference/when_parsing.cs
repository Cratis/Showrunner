// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_ImageReference;

public class when_parsing : Specification
{
    [Fact] void should_name_the_docker_hub_registry_and_library_of_a_bare_image() => ImageReference.Parse("nginx:1.27")!.Version.ShouldEqual("docker.io/library/nginx:1.27");
    [Fact] void should_name_the_docker_hub_registry_of_an_image_with_an_owner() => ImageReference.Parse("cratis/stage:1.2.3")!.Version.ShouldEqual("docker.io/cratis/stage:1.2.3");
    [Fact] void should_keep_the_registry_of_a_qualified_image() => ImageReference.Parse("ghcr.io/keldakraft/app:0.1.2")!.Version.ShouldEqual("ghcr.io/keldakraft/app:0.1.2");
    [Fact] void should_read_a_registry_with_a_port() => ImageReference.Parse("registry.local:5000/team/app:7")!.Version.ShouldEqual("registry.local:5000/team/app:7");
    [Fact] void should_call_an_image_without_a_tag_latest() => ImageReference.Parse("ghcr.io/x/y")!.Version.ShouldEqual("ghcr.io/x/y:latest");
    [Fact] void should_read_a_digest_with_the_prefix_of_a_pod_status() => ImageReference.Parse("docker-pullable://ghcr.io/x/y@sha256:abc")!.Version.ShouldEqual("ghcr.io/x/y@sha256:abc");
    [Fact] void should_not_take_an_image_id_for_a_reference() => ImageReference.Parse("sha256:0123456789abcdef").ShouldBeNull();
    [Fact] void should_not_take_an_empty_text_for_a_reference() => ImageReference.Parse("  ").ShouldBeNull();
}
#endif
