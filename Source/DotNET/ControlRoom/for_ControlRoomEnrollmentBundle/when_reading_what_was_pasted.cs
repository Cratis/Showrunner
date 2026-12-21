// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentBundle;

public class when_reading_what_was_pasted : Specification
{
    bool _bundleRead;
    ControlRoomEnrollmentBundle _bundle;
    bool _plainRead;
    ControlRoomEnrollmentBundle _plain;
    bool _nonsenseRead;

    void Because()
    {
        var formatted = new ControlRoomEnrollmentBundle("cfe1.kernel", "cfe1.controlroom", "https://tunnel.example.com", "ab12").Format();
        _bundleRead = ControlRoomEnrollmentBundle.TryParse("  " + formatted + "\n", out _bundle);
        _plainRead = ControlRoomEnrollmentBundle.TryParse("cfe1.kernel", out _plain);
        _nonsenseRead = ControlRoomEnrollmentBundle.TryParse("cro1.not-base64!", out _);
    }

    [Fact] void should_read_a_bundle() => _bundleRead.ShouldBeTrue();
    [Fact] void should_find_the_code_of_the_kernel_in_it() => _bundle.Kernel.ShouldEqual("cfe1.kernel");
    [Fact] void should_find_the_code_of_the_control_room_in_it() => _bundle.ControlRoom.ShouldEqual("cfe1.controlroom");
    [Fact] void should_find_the_tunnel_address_in_it() => _bundle.Tunnel.ShouldEqual("https://tunnel.example.com");
    [Fact] void should_find_the_pin_of_the_tunnel_certificate_in_it() => _bundle.TunnelPin.ShouldEqual("ab12");
    [Fact] void should_read_a_plain_code_as_the_kernel_only() => (_plainRead && _plain.Kernel == "cfe1.kernel" && !_plain.HasControlRoom).ShouldBeTrue();
    [Fact] void should_refuse_what_is_not_a_bundle() => _nonsenseRead.ShouldBeFalse();
}
#endif
