// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Performances.given;

namespace Cratis.Showrunner.StageManager.Performances.for_AnteContract;

public class when_branding_ante : Specification
{
    IReadOnlyDictionary<string, string> _variables;

    void Because() => _variables = AnteContract.EnvironmentVariables(ProxySamples.ConfiguredApplication());

    [Fact] void should_set_the_logo() => _variables["Ante__LogoUrl"].ShouldEqual("/lobby/brand/logo.svg");
    [Fact] void should_set_the_stylesheet() => _variables["Ante__CustomCssUrl"].ShouldEqual("/lobby/brand/lobby.css");
    [Fact] void should_serve_the_pages_under_the_lobby_path() => _variables["Ante__PathBase"].ShouldEqual("/lobby");
    [Fact] void should_trust_the_identity_authproxy_forwards() => _variables["Cratis__Arc__TrustForwardedIdentityHeaders"].ShouldEqual("true");
    [Fact] void should_set_the_tab_title() => _variables["Ante__PageTitle"].ShouldEqual("Crm");
    [Fact] void should_set_the_splash_message() => _variables["Ante__SplashMessage"].ShouldEqual("Loading Crm");
    [Fact] void should_reserve_the_first_name() => _variables["Ante__Organization__ReservedNames__0"].ShouldEqual("admin");
    [Fact] void should_reserve_the_second_name() => _variables["Ante__Organization__ReservedNames__1"].ShouldEqual("api");
    [Fact] void should_answer_to_the_named_audience() => _variables["Ante__Audience"].ShouldEqual("crm.front-door");
    [Fact] void should_address_what_nobody_asked_for_to_the_named_audience() => _variables["Ante__OperatorAudience"].ShouldEqual("crm.team");
    [Fact] void should_hold_sign_ups_for_review() => _variables["Ante__Onboarding__RegistrationReview"].ShouldEqual("true");
}
#endif
