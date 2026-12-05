// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.for_BoxOfficeServiceCollectionExtensions.when_adding_box_office;

public class without_audiences : Specification
{
    Exception? _error;

    void Because()
    {
        var services = new ServiceCollection();
        services.AddBoxOffice();
        using var provider = services.BuildServiceProvider();
        _error = Catch.Exception(() => _ = provider.GetRequiredService<IOptions<BoxOfficeOptions>>().Value);
    }

    [Fact] void should_refuse_to_start_without_audiences() => _error.ShouldBeOfExactType<OptionsValidationException>();
}
#endif
