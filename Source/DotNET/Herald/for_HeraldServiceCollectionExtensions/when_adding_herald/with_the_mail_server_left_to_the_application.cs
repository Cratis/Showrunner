// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.for_HeraldServiceCollectionExtensions.when_adding_herald;

public class with_the_mail_server_left_to_the_application : Specification
{
    string _folder;
    HeraldOptions _options;
    OptionsValidationException _exception;

    void Because()
    {
        _folder = Directory.CreateTempSubdirectory("herald-").FullName;
        var services = new ServiceCollection();
        services.AddHerald(options =>
        {
            options.TemplatesFolder = _folder;
            options.Sender.Address = "sender@example.com";
            options.DecidedByApplication = true;
        });
        using var provider = services.BuildServiceProvider();
        try
        {
            _options = provider.GetRequiredService<IOptions<HeraldOptions>>().Value;
        }
        catch (OptionsValidationException exception)
        {
            _exception = exception;
        }
    }

    void Destroy() => Directory.Delete(_folder);

    [Fact] void should_accept_it() => Assert.Null(_exception);
    [Fact] void should_have_no_server_of_its_own() => Assert.Empty(_options.Smtp.Host);
}
#endif
