// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Generates, renews and rotates what AuthProxy and the per-application Cratis Identity of a Performance share: the key AuthProxy signs its calls
/// with and the certificate the service answers over HTTPS with.
/// </summary>
public static class IdentityKeys
{
    /// <summary>
    /// Gets the material a Performance needs, keeping what it has, renewing what is about to expire and replacing all of it when the rotation is raised.
    /// </summary>
    /// <param name="existing">The material that is stored, or null when there is none.</param>
    /// <param name="rotation">The rotation the keys belong to.</param>
    /// <param name="rotate">Whether the rotation was raised, so the key and the authority are replaced.</param>
    /// <param name="retainPrevious">How many replaced keys and authorities stay trusted.</param>
    /// <param name="hosts">The names the service answers to, the first being its Service.</param>
    /// <param name="authorityName">What the certificate authority is called.</param>
    /// <param name="now">The time.</param>
    /// <returns>The material.</returns>
    public static IdentityMaterial Ensure(IdentityMaterial? existing, int rotation, bool rotate, int retainPrevious, IReadOnlyList<string> hosts, string authorityName, DateTimeOffset now)
    {
        var retain = Math.Clamp(retainPrevious, 0, ForwardedIdentityKeys.MaximumPrevious);
        if (existing is null)
        {
            var authority = ForwardedIdentityKeys.NewAuthority(authorityName, now);
            return new(ForwardedIdentityKeys.NewKey(rotation), [], authority, [], ForwardedIdentityKeys.IssueServerCertificate(authority, hosts, now), ForwardedIdentityKeys.NewKey(rotation));
        }

        // The authority must outlive every certificate it issues, so it is replaced a full certificate lifetime ahead.
        var authorityEnds = ForwardedIdentityKeys.ExpiresAt(existing.Authority.CertificatePem) - now < ForwardedIdentityKeys.CertificateLifetime + ForwardedIdentityKeys.RenewBefore;
        if (rotate || authorityEnds)
        {
            var authority = ForwardedIdentityKeys.NewAuthority(authorityName, now);
            return new(
                rotate ? ForwardedIdentityKeys.NewKey(rotation) : existing.Current,
                rotate ? [.. new[] { existing.Current }.Concat(existing.Tenants is null ? [] : [existing.Tenants]).Concat(existing.Previous).Take(retain * 2)] : [.. existing.Previous.Take(retain * 2)],
                authority,
                [.. new[] { existing.Authority.CertificatePem }.Concat(existing.PreviousAuthorities).Take(retain)],
                ForwardedIdentityKeys.IssueServerCertificate(authority, hosts, now),
                rotate || existing.Tenants is null ? ForwardedIdentityKeys.NewKey(rotation) : existing.Tenants);
        }

        var kept = existing with
        {
            Previous = [.. existing.Previous.Take(retain * 2)],
            PreviousAuthorities = [.. existing.PreviousAuthorities.Take(retain)],
            Tenants = existing.Tenants ?? ForwardedIdentityKeys.NewKey(rotation)
        };
        return ForwardedIdentityKeys.ExpiresAt(existing.Server.CertificatePem) - now < ForwardedIdentityKeys.RenewBefore || !Names(existing.Server.CertificatePem, hosts)
            ? kept with { Server = ForwardedIdentityKeys.IssueServerCertificate(existing.Authority, hosts, now) }
            : kept;
    }

    static bool Names(string certificatePem, IReadOnlyList<string> hosts)
    {
        using var certificate = X509Certificate2.CreateFromPem(certificatePem);
        var names = certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().SelectMany(extension => extension.EnumerateDnsNames()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return hosts.All(names.Contains);
    }
}
