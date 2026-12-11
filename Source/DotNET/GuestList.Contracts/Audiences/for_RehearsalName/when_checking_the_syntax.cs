// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.GuestList.Contracts.Audiences.for_RehearsalName;

/// <summary>
/// A rehearsal name starts with a letter and holds letters, digits and hyphens, up to 32 characters, and is never one of the
/// names that mean production.
/// </summary>
public class when_checking_the_syntax : Specification
{
    bool _staging;
    bool _withDigitsAndHyphen;
    bool _longest;
    bool _tooLong;
    bool _empty;
    bool _missing;
    bool _startingWithDigit;
    bool _withUnderscore;
    bool _production;
    bool _main;

    void Because()
    {
        _staging = RehearsalName.IsValidName("Staging");
        _withDigitsAndHyphen = RehearsalName.IsValidName("partner-test2");
        _longest = RehearsalName.IsValidName(new string('a', RehearsalName.MaxLength));
        _tooLong = RehearsalName.IsValidName(new string('a', RehearsalName.MaxLength + 1));
        _empty = RehearsalName.IsValidName(string.Empty);
        _missing = RehearsalName.IsValidName(null);
        _startingWithDigit = RehearsalName.IsValidName("2Staging");
        _withUnderscore = RehearsalName.IsValidName("partner_test");
        _production = RehearsalName.IsValidName("production");
        _main = RehearsalName.IsValidName("MAIN");
    }

    [Fact] void should_accept_a_plain_name() => Assert.True(_staging);
    [Fact] void should_accept_digits_and_hyphens() => Assert.True(_withDigitsAndHyphen);
    [Fact] void should_accept_the_longest_name() => Assert.True(_longest);
    [Fact] void should_refuse_a_name_that_is_too_long() => Assert.False(_tooLong);
    [Fact] void should_refuse_an_empty_name() => Assert.False(_empty);
    [Fact] void should_refuse_no_name() => Assert.False(_missing);
    [Fact] void should_refuse_a_name_starting_with_a_digit() => Assert.False(_startingWithDigit);
    [Fact] void should_refuse_an_underscore() => Assert.False(_withUnderscore);
    [Fact] void should_refuse_production_in_any_case() => Assert.False(_production);
    [Fact] void should_refuse_main_in_any_case() => Assert.False(_main);
}
#endif
