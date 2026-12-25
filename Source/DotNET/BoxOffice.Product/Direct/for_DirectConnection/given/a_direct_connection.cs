// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct.for_DirectConnection.given;

public class a_direct_connection : Specification
{
    protected const string Code = "the-enrollment-code";
    protected const string Endpoint = "https://chronicle.example.com:35000";
    protected const string Tunnel = "https://tunnel.example.com";
    protected static readonly string ControlRoomCode = ControlRoomCodeAt(Tunnel);

    protected static string ControlRoomCodeAt(string endpoint) =>
        new Cratis.Showrunner.ControlRoom.ControlRoomEnrollmentCode(endpoint, "ab12", "shop.0011223344556677", "a-secret").Format();

    protected BoxOfficeProductOptions _options;
    protected IDirectEnrollment _enrollment;
    protected InMemoryDirectLinkRecord _record;
    protected IControlRoomRegistration _controlRooms;
    protected DirectConnection _connection;

    protected void Redeems() =>
        _enrollment.Redeem(Arg.Any<DirectEnrollmentRequest>(), Arg.Any<CancellationToken>()).Returns(new DirectRedemptionResult(DirectRedemption.Redeemed, Endpoint));

    protected void Connects(DirectLinkHealth health)
    {
        _enrollment.Verify(Arg.Any<CancellationToken>()).Returns(health);
        ((IDirectEnrollmentVerifiesAfterRedeeming)_enrollment).VerifyAfterRedeeming(Arg.Any<CancellationToken>()).Returns(health);
        ((IDirectEnrollmentVerifiesAfterRedeeming)_enrollment).VerifyAtOnce(Arg.Any<CancellationToken>()).Returns(health);
    }

    void Establish()
    {
        _options = new() { Direct = new() { Enabled = true } };
        _enrollment = Substitute.For<IDirectEnrollment, IDirectEnrollmentVerifiesAfterRedeeming>();
        _record = new();
        _controlRooms = Substitute.For<IControlRoomRegistration>();
        var wrapped = Options.Create(_options);
        _connection = new(_enrollment, _record, new(wrapped, TimeProvider.System), wrapped, Microsoft.Extensions.Logging.Abstractions.NullLogger<DirectConnection>.Instance, _controlRooms);
    }
}
#endif
