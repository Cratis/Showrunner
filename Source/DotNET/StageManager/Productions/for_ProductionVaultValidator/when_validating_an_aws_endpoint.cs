// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionVaultValidator;

public class when_validating_an_aws_endpoint : Specification
{
    [Theory]
    [InlineData("http://kms:4566")]
    [InlineData("https://kms.example.test")]
    void should_accept_an_http_or_https_endpoint(string endpoint) => Validate(endpoint).ShouldBeEmpty();

    [Theory]
    [InlineData("")]
    [InlineData("kms.example.test")]
    [InlineData("ftp://kms.example.test")]
    [InlineData("http://")]
    [InlineData("https://dummy-user:dummy-password@kms.example.test")]
    [InlineData("https://@kms.example.test")]
    [InlineData("https://kms.example.test?credential=dummy")]
    [InlineData("https://kms.example.test#fragment")]
    [InlineData("https://kms.example.test/%22")]
    [InlineData("https://kms.example.test/\"")]
    [InlineData("https://kms.example.test\n")]
    void should_refuse_an_invalid_endpoint_without_echoing_it(string endpoint)
    {
        var problem = Validate(endpoint).Single();
        problem.ShouldContain("cloud.settings.endpoint");
        (endpoint.Length == 0 || !problem.Contains(endpoint, StringComparison.Ordinal)).ShouldBeTrue();
        problem.Contains("dummy", StringComparison.Ordinal).ShouldBeFalse();
    }

    static IReadOnlyList<string> Validate(string endpoint)
    {
        var spec = ProductionSamples.External();
        spec.Vault.Mode = ProductionModes.Managed;
        spec.Vault.Managed.Unseal = new()
        {
            Mode = ProductionVaultUnseal.CloudKeyService,
            Cloud = new()
            {
                Provider = VaultCloudProviders.Aws,
                Settings = new Dictionary<string, string> { ["region"] = "eu-west-1", ["kmsKeyId"] = "key", ["endpoint"] = endpoint }
            }
        };
        return ProductionValidator.Validate(spec);
    }
}
#endif
