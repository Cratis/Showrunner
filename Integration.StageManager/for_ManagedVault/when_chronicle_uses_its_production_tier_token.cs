// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using Cratis.Showrunner.StageManager.Integration.given;

namespace Cratis.Showrunner.StageManager.Integration.for_ManagedVault;

/// <summary>
/// The production-tier token can use Chronicle's key paths and renew itself, but not administer Vault or read another mount.
/// </summary>
[Collection(VaultCollection.Name)]
public class when_chronicle_uses_its_production_tier_token : Specification
{
    const string StoreKeyPath = "secret/data/k1/Synthetic/tenant/keys/2";

    HttpStatusCode _storeWrite;
    bool _storeKeyMatches;
    bool _legacyKeyMatches;
    HttpStatusCode _legacyWrite;
    HttpStatusCode _policyList;
    HttpStatusCode _otherMountRead;
    HttpStatusCode _tokenCreation;
    HttpStatusCode _renewal;

    async Task Because()
    {
        _storeWrite = await Status(HttpMethod.Post, StoreKeyPath, Vault.KeyBody);
        _storeKeyMatches = await ReadsKey(StoreKeyPath);
        _legacyKeyMatches = await ReadsKey(Vault.LegacyPath);
        _legacyWrite = await Status(HttpMethod.Post, Vault.LegacyPath, Vault.KeyBody);
        _policyList = await Status(HttpMethod.Get, Vault.PoliciesPath);
        _otherMountRead = await Status(HttpMethod.Get, Vault.OtherMountPath);
        _tokenCreation = await Status(HttpMethod.Post, Vault.CreateTokenPath, "{}");
        _renewal = await Status(HttpMethod.Post, "auth/token/renew-self");
    }

    [Fact] void should_write_a_key_under_its_store() => (_storeWrite, _storeKeyMatches).ShouldEqual((HttpStatusCode.OK, true));
    [Fact] void should_read_a_key_under_secret() => _legacyKeyMatches.ShouldBeTrue();
    [Fact] void should_not_write_a_key_outside_its_store() => _legacyWrite.ShouldEqual(HttpStatusCode.Forbidden);
    [Fact] void should_not_read_the_policies() => _policyList.ShouldEqual(HttpStatusCode.Forbidden);
    [Fact] void should_not_read_another_mount() => _otherMountRead.ShouldEqual(HttpStatusCode.Forbidden);
    [Fact] void should_not_create_tokens() => _tokenCreation.ShouldEqual(HttpStatusCode.Forbidden);
    [Fact] void should_renew_itself() => _renewal.ShouldEqual(HttpStatusCode.OK);

    static async Task<HttpStatusCode> Status(HttpMethod method, string path, string? body = null)
    {
        using var response = await Vault.Current.AsChronicle(method, path, body);
        return response.StatusCode;
    }

    static async Task<bool> ReadsKey(string path)
    {
        using var response = await Vault.Current.AsChronicle(HttpMethod.Get, path);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return false;
        }

        using var key = await Vault.ReadJson(response);
        return key.RootElement.GetProperty("data").GetProperty("data").GetProperty("key").ValueEquals(Vault.Key);
    }
}
