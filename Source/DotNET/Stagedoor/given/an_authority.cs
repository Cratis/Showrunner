// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Authority;
using Cratis.Showrunner.Stagedoor.Storage;
using Cratis.Showrunner.Stagedoor.Verification;

namespace Cratis.Showrunner.Stagedoor.given;

/// <summary>
/// An authority for the trust domain <c>cratis.test</c>, with a store, a clock and a verifier.
/// </summary>
public class an_authority : Specification
{
    protected static readonly Guid _environment = Guid.Parse("11111111-2222-3333-4444-555555555555");
    protected InMemoryStagedoorStore _store;
    protected ManualTime _time;
    protected StagedoorAuthority _authority;
    protected StagedoorVerifier _verifier;
    protected StagedoorAuthorityOptions _options;

    protected static byte[] NewKey(out ECDsa key)
    {
        key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return key.ExportSubjectPublicKeyInfo();
    }

    void Establish()
    {
        _store = new();
        _time = new();
        _options = new() { TrustDomain = "cratis.test", Endpoint = "https://link.cratis.test" };
        _authority = new(_store, new AesGcmRootKeyProtection(RandomNumberGenerator.GetBytes(32)), _time, _options);
        _verifier = new(_store, "cratis.test", _time);
    }
}
#endif
