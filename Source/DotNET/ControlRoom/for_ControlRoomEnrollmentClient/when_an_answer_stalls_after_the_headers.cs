// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Net;
using Cratis.Showrunner.ControlRoom.given;

namespace Cratis.Showrunner.ControlRoom.for_ControlRoomEnrollmentClient;

public class when_an_answer_stalls_after_the_headers : an_enrollment_authority
{
    ControlRoomCredentials? _stalled;
    ControlRoomCredentials? _redeemed;

    async Task Because()
    {
        _answer = _ => new(HttpStatusCode.OK) { Content = new StreamContent(new stalled_stream(_clock.Expire)) };
        _stalled = await _client.Redeem(_code, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10), TimeProvider.System);
        _answer = Complete;
        _redeemed = await _client.Redeem(_code, CancellationToken.None);
    }

    [Fact] void should_give_up_on_the_answer() => _stalled.ShouldBeNull();
    [Fact] void should_recover_with_the_same_key() => _requestedKeys[1].ShouldEqual(_requestedKeys[0]);
    [Fact] void should_enroll_when_retried() => _redeemed.ShouldNotBeNull();

    sealed class stalled_stream(Action reading) : MemoryStream
    {
        public override bool CanSeek => false;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            reading();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
#endif
