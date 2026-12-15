// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.GuestList.for_GuestListServiceCollectionExtensions;

/// <summary>
/// GuestList refuses to start without the audience of the operator it reports to, because Chronicle refuses
/// an append of the role and decision facts without one (Cratis/Showrunner#238).
/// </summary>
public class when_adding_guest_list_without_an_operator_audience : Specification
{
    Exception _exception;

    void Because()
    {
        var provider = new ServiceCollection()
            .AddGuestList(options => options.Product = "ledger")
            .BuildServiceProvider();
        _exception = Catch.Exception(() => _ = provider.GetRequiredService<IOptions<GuestListOptions>>().Value);
    }

    [Fact] void should_fail_validation() => _exception.ShouldBeOfExactType<OptionsValidationException>();

    [Fact] void should_name_the_missing_option() => _exception.Message.ShouldContain("GuestListOptions.OperatorAudience");
}
#endif
