// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Operator;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.for_OperatorDeclaration.when_building;

public class from_the_templates_folder : given.a_templates_folder
{
    EmailKindsDeclared _declaration;
    EmailKindsDeclared _again;
    string _json;

    void Because()
    {
        _options.Smtp.Password = "never-in-the-declaration";
        _options.Operator.Environment = "production";
        _options.Operator.RequestableKinds = ["invitation"];
        var declaration = new OperatorDeclaration(Options.Create(_options), new OperatorOverrides(), Microsoft.Extensions.Logging.Abstractions.NullLogger<OperatorDeclaration>.Instance);
        _declaration = declaration.Build();
        _again = declaration.Build();
        _json = JsonSerializer.Serialize(_declaration);
    }

    [Fact] void should_declare_each_kind_once() => _declaration.Kinds.Select(kind => kind.Kind).ShouldContainOnly("invitation");
    [Fact] void should_list_the_languages_with_a_template() => _declaration.Kinds.Single().Languages.Select(language => language.Language).ShouldContainOnly("en", "nb");
    [Fact] void should_say_which_languages_have_a_preview() => _declaration.Kinds.Single().Languages.Single(language => language.Language == "en").HasPreview.ShouldBeTrue();
    [Fact] void should_list_the_values_and_which_are_required() => _declaration.Kinds.Single().Values.Single(value => value.Name == "invitation.link").Required.ShouldBeTrue();
    [Fact] void should_say_the_kind_can_be_requested() => _declaration.Kinds.Single().Requestable.ShouldBeTrue();
    [Fact] void should_carry_the_look_and_the_sender_name() => (_declaration.BrandColor, _declaration.Footer, _declaration.SenderName).ShouldEqual(("#0b5fff", "Ledger AS, Oslo", "Ledger"));
    [Fact] void should_declare_the_same_thing_twice() => JsonSerializer.Serialize(_again).ShouldEqual(_json);
    [Fact] void should_carry_no_credential() => _json.ShouldNotContain("never-in-the-declaration");
}
#endif
