// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.ControlRoom.for_ControlRoomTextAnswer;

public class when_making_an_answer_from_text : Specification
{
    ControlRoomTextAnswer _answer;
    ControlRoomTextAnswer _small;

    void Because()
    {
        _answer = ControlRoomTextAnswer.Of(new string('é', 1000) + " password=supersecretvalue", 100);
        _small = ControlRoomTextAnswer.Of("password=supersecretvalue", 1000);
    }

    [Fact] void should_cut_it_to_the_byte_cap() => _answer.Bytes.ShouldBeLessThanOrEqual(100);
    [Fact] void should_say_it_was_cut() => _answer.Truncated.ShouldBeTrue();
    [Fact] void should_not_cut_a_character_in_two() => _answer.Text.ShouldNotContain("\uFFFD");
    [Fact] void should_mask_the_secret_in_a_short_answer() => _small.Text.ShouldNotContain("supersecretvalue");
    [Fact] void should_say_how_many_it_masked() => _small.Redacted.ShouldEqual(1);
    [Fact] void should_not_say_a_short_answer_was_cut() => _small.Truncated.ShouldBeFalse();
}
#endif
