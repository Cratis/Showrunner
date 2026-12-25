// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomSpecValidator;

public class when_looking_for_a_problem : Specification
{
    static readonly ControlRoomOptions _options = new(true, "showrunner");

    static ControlRoom In(string @namespace, Action<ControlRoomSpec> configure)
    {
        var controlRoom = new ControlRoom { Metadata = new() { Name = "direct", NamespaceProperty = @namespace }, Spec = new() };
        configure(controlRoom.Spec);
        return controlRoom;
    }

    [Fact] void should_accept_one_that_acts_in_its_own_namespace() => ControlRoomSpecValidator.Problem(In("shop", _ => _.Namespaces = ["shop"]), _options).ShouldBeNull();
    [Fact] void should_accept_every_operation_the_protocol_has() => ControlRoomSpecValidator.Problem(In("shop", _ => _.AllowedOperations = [.. ControlRoomOperations.All]), _options).ShouldBeNull();
    [Fact] void should_refuse_an_operation_nobody_knows() => ControlRoomSpecValidator.Problem(In("shop", _ => _.AllowedOperations = ["delete-everything"]), _options).ShouldNotBeNull();
    [Fact] void should_refuse_one_in_a_managed_namespace_that_names_another() => ControlRoomSpecValidator.Problem(In("shop", _ => _.Namespaces = ["shop", "warehouse"]), _options).ShouldNotBeNull();
    [Fact] void should_accept_the_installations_own_naming_other_namespaces() => ControlRoomSpecValidator.Problem(In("showrunner", _ => _.Namespaces = ["shop", "warehouse"]), _options).ShouldBeNull();
    [Fact] void should_accept_another_namespace_when_the_installation_allows_it() => ControlRoomSpecValidator.Problem(In("shop", _ => _.Namespaces = ["warehouse"]), _options with { CrossNamespace = true }).ShouldBeNull();
    [Fact] void should_refuse_a_namespace_that_is_not_a_name() => ControlRoomSpecValidator.Problem(In("showrunner", _ => _.Namespaces = ["../kube-system"]), _options).ShouldNotBeNull();
    [Fact] void should_refuse_an_endpoint_that_is_not_https() => ControlRoomSpecValidator.Problem(In("shop", _ => _.Endpoint = "http://tunnel.example.com"), _options).ShouldNotBeNull();
    [Fact] void should_refuse_a_secret_name_that_reaches_elsewhere() => ControlRoomSpecValidator.Problem(In("shop", _ => _.CertificateSecretName = "../other/secrets/x"), _options).ShouldNotBeNull();
}
#endif
