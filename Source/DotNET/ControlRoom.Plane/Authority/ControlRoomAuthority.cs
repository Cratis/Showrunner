// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using Cratis.Showrunner.ControlRoom.Host;
using Cratis.Showrunner.ControlRoom.Plane.Events;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.ControlRoom.Plane.Authority;

/// <summary>
/// The control plane's certificate authority: loads it from the key store, or makes it the first time and keeps it, issues the tunnel's server
/// certificate from it, and knows an environment by what was recorded about it.
/// </summary>
/// <param name="keyStore">Where the authority is kept.</param>
/// <param name="eventStores">Where the environments are recorded.</param>
/// <param name="options">The <see cref="ControlRoomPlaneOptions"/>.</param>
/// <param name="timeProvider">The clock.</param>
public class ControlRoomAuthority(IControlRoomKeyStore keyStore, IControlRoomEventStores eventStores, IOptions<ControlRoomPlaneOptions> options, TimeProvider timeProvider) : IControlRoomAuthority, IControlRoomCertificates, IDisposable
{
    static readonly TimeSpan _renewServerCertificateWhenLeft = TimeSpan.FromDays(30);
    readonly Lock _gate = new();
    X509Certificate2? _authority;
    X509Certificate2? _server;

    /// <inheritdoc/>
    public X509Certificate2 GetAuthority()
    {
        lock (_gate)
        {
            return Authority();
        }
    }

    /// <inheritdoc/>
    public X509Certificate2 GetSigningCertificate()
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (_server is null || new DateTimeOffset(_server.NotAfter) - now < _renewServerCertificateWhenLeft)
            {
                var authority = Authority();
                var plane = options.Value;
                var host = new Uri(plane.Endpoint).Host;
                var notAfter = now + plane.ServerCertificateLifetime;
                var authorityEnds = new DateTimeOffset(authority.NotAfter);
                var notBefore = now - TimeSpan.FromMinutes(5);
                _server?.Dispose();
                _server = ControlRoomCertificateAuthority.IssueServer(authority, host, notBefore < new DateTimeOffset(authority.NotBefore) ? new DateTimeOffset(authority.NotBefore) : notBefore, notAfter > authorityEnds ? authorityEnds : notAfter);
            }

            return _server;
        }
    }

    /// <inheritdoc/>
    public async Task<string?> Resolve(string identity, CancellationToken cancellationToken) =>
        Environments.ControlRoomEnvironmentIds.IsValid(identity) && Enrolled(await SinceLastRevocation(identity)) ? identity : null;

    /// <inheritdoc/>
    public async Task<string?> Resolve(X509Certificate2 certificate, CancellationToken cancellationToken)
    {
        var identity = ControlRoomChain.GetIdentity(certificate);
        if (identity is null || !Environments.ControlRoomEnvironmentIds.IsValid(identity))
        {
            return null;
        }

        // The certificate must be one that was issued since the environment was last revoked. A certificate from before a revocation stays refused
        // after the environment is enrolled again, and one that was never recorded here, such as one signed with a copied authority key, is refused too.
        var events = await SinceLastRevocation(identity);
        var serial = certificate.SerialNumber;
        return Enrolled(events) && events.Any(_ => _ is ControlRoomCertificateIssued issued && string.Equals(issued.Serial, serial, StringComparison.OrdinalIgnoreCase))
            ? identity
            : null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _authority?.Dispose();
        _server?.Dispose();
        GC.SuppressFinalize(this);
    }

    static bool Enrolled(object[] sinceLastRevocation) => sinceLastRevocation.Any(_ => _ is ControlRoomEnrollmentRedeemed);

    async Task<object[]> SinceLastRevocation(string identity)
    {
        var eventStore = await eventStores.Get();
        var eventTypes = new[] { typeof(ControlRoomEnrollmentRedeemed), typeof(ControlRoomEnvironmentRevoked), typeof(ControlRoomCertificateIssued) }.Select(eventStore.EventTypes.GetEventTypeFor).ToArray();
        var events = (await eventStore.EventLog.GetForEventSourceIdAndEventTypes(new EventSourceId(identity), eventTypes)).Select(_ => _.Content).ToArray();
        return events[(Array.FindLastIndex(events, _ => _ is ControlRoomEnvironmentRevoked) + 1)..];
    }

    X509Certificate2 Authority()
    {
        if (_authority is not null)
        {
            return _authority;
        }

        // The load happens once, at the first use, and blocks the one caller that needs it: the key store is the only thing that can say which authority this is.
        _authority = Task.Run(Load).GetAwaiter().GetResult();
        return _authority;
    }

    async Task<X509Certificate2> Load()
    {
        var keys = await keyStore.Load(CancellationToken.None);
        if (keys is not null)
        {
            return keys.ToCertificate();
        }

        var now = timeProvider.GetUtcNow();
        using var created = ControlRoomCertificateAuthority.CreateAuthority("Control room authority", now - TimeSpan.FromMinutes(5), now + options.Value.AuthorityLifetime);
        if (await keyStore.TryCreate(ControlRoomKeys.From(created), CancellationToken.None))
        {
            return ControlRoomKeys.From(created).ToCertificate();
        }

        // Another process kept its authority first, and that is the one.
        return (await keyStore.Load(CancellationToken.None) ?? throw new InvalidOperationException("The control room authority was created by another process, but it cannot be read.")).ToCertificate();
    }
}
