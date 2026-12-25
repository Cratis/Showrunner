// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.ControlRoom;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The state machine of the link to Chronicle: not configured, redeemed, closed. It is the one place that redeems a
/// code, whether it comes from the page or from configuration.
/// </summary>
/// <remarks>
/// A code is only redeemed once. When redeeming succeeds but connecting fails, the credentials stay stored and the next
/// attempt connects with them, needing no code. Once the first exchange succeeds the link is closed for good, and it only
/// opens again when re-enrollment is allowed and the link can never work again.
/// </remarks>
/// <param name="enrollment">The <see cref="IDirectEnrollment"/> port.</param>
/// <param name="record">The <see cref="IDirectLinkRecord"/> that keeps the state.</param>
/// <param name="limiter">The <see cref="AttemptLimiter"/>.</param>
/// <param name="options">The <see cref="BoxOfficeProductOptions"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
/// <param name="controlRooms">The <see cref="IControlRoomRegistration"/> that sets up the control room, when the product has one.</param>
[Singleton]
public class DirectConnection(
    IDirectEnrollment enrollment,
    IDirectLinkRecord record,
    AttemptLimiter limiter,
    IOptions<BoxOfficeProductOptions> options,
    ILogger<DirectConnection> logger,
    IControlRoomRegistration? controlRooms = null) : IDisposable
{
    /// <summary>
    /// The longest enrollment code that is considered.
    /// </summary>
    public const int MaximumCodeLength = 4096;

    readonly SemaphoreSlim _gate = new(1, 1);

    DirectConnectionOptions Settings => options.Value.Direct;

    /// <inheritdoc/>
    public void Dispose()
    {
        _gate.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Gets the state of the link, which opens it again when that is allowed and the link can never work again.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="DirectLinkState"/>.</returns>
    public async Task<DirectLinkState> Current(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await Read(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Makes an attempt to link the product: redeems the code when none has been redeemed, then connects.
    /// </summary>
    /// <param name="code">The enrollment code; it is not needed, and ignored, once one has been redeemed.</param>
    /// <param name="endpoint">A manually typed endpoint, or empty to use the one the code carries.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="DirectAttemptResult"/>.</returns>
    public async Task<DirectAttemptResult> Attempt(string? code, string? endpoint, CancellationToken cancellationToken) =>
        await Attempt(code, endpoint, null, cancellationToken);

    /// <summary>
    /// Makes an attempt, as the page does.
    /// </summary>
    /// <param name="code">The pasted code, or null when the link is already redeemed.</param>
    /// <param name="endpoint">A manually typed link endpoint, or empty to use the one the code carries. Ignored when the deployment sets <see cref="DirectConnectionOptions.LinkEndpoint"/>.</param>
    /// <param name="tunnel">A manually typed tunnel endpoint, or empty to use the one the bundle carries. Ignored when the deployment sets <see cref="DirectConnectionOptions.TunnelEndpoint"/>.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="DirectAttemptResult"/>.</returns>
    public async Task<DirectAttemptResult> Attempt(string? code, string? endpoint, string? tunnel, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            // What the deployment decides is used, and the person is not asked for it. A configured link pins the host the code must carry.
            endpoint = Settings.LinkEndpoint.Length > 0 ? null : endpoint;
            tunnel = Settings.TunnelEndpoint.Length > 0 ? Settings.TunnelEndpoint : tunnel;

            var state = await Read(cancellationToken);

            // A link that is redeemed but does not work is replaced by a code the person pasted: they made a new one in Cratis Direct.
            if (state.Stage == DirectLinkStage.Redeemed && !string.IsNullOrWhiteSpace(code))
            {
                await record.Reopened(cancellationToken);
                logger.Reopened();
                state = await record.Read(cancellationToken);
            }

            if (state.Stage == DirectLinkStage.Closed)
            {
                return DirectAttemptResult.Closed;
            }

            if (state.Stage == DirectLinkStage.NotConfigured && (string.IsNullOrWhiteSpace(code) || code.Length > MaximumCodeLength))
            {
                return DirectAttemptResult.NoCode;
            }

            if (state.Stage == DirectLinkStage.NotConfigured && !(EndpointAllowed(endpoint) && TunnelAllowed(tunnel)))
            {
                logger.EndpointRefused();
                return DirectAttemptResult.EndpointRefused;
            }

            if (!limiter.TryAcquire())
            {
                logger.TooManyAttempts();
                return DirectAttemptResult.TooManyAttempts;
            }

            var redeemed = state.Stage == DirectLinkStage.NotConfigured;
            if (redeemed)
            {
                var refused = await Redeem(code!.Trim(), endpoint, tunnel, cancellationToken);
                if (refused is not null)
                {
                    return refused.Value;
                }
            }

            return await Connect(redeemed, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    static bool Https(string value, out Uri uri) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri!) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;

    static bool TunnelAllowed(string? tunnel) => string.IsNullOrWhiteSpace(tunnel) || Https(tunnel, out _);

    static bool SameAuthority(Uri one, Uri other) => one.Authority.Equals(other.Authority, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Decides whether the control room's part of a bundle may be handed to the operator. The address that counts is the one inside the control room's
    /// own code, because that is the one the operator enrolls with; the address the bundle carries beside it is only checked for agreeing with it.
    /// </summary>
    /// <param name="bundle">The bundle.</param>
    /// <param name="expected">The tunnel address the deployment sets or the person typed, when there is one.</param>
    /// <param name="pinnedHost">The host the link to Chronicle is pinned to, when there is one.</param>
    /// <returns>What the part is and where it points.</returns>
    static ControlRoomPart ControlRoomOf(ControlRoomEnrollmentBundle bundle, string? expected, string pinnedHost)
    {
        if (!bundle.HasControlRoom)
        {
            return new(ControlRoomPartTrust.None, string.Empty);
        }

        if (!ControlRoomEnrollmentCode.TryParse(bundle.ControlRoom, out var code) || !Https(code.Endpoint, out var carried))
        {
            return new(ControlRoomPartTrust.Malformed, string.Empty);
        }

        if (bundle.Tunnel.Length > 0 && !(Https(bundle.Tunnel, out var said) && SameAuthority(said, carried)))
        {
            return new(ControlRoomPartTrust.Refused, string.Empty);
        }

        var address = carried.GetLeftPart(UriPartial.Authority);
        if (!string.IsNullOrWhiteSpace(expected))
        {
            return Https(expected, out var wanted) && SameAuthority(wanted, carried) ? new(ControlRoomPartTrust.Pinned, address) : new(ControlRoomPartTrust.Refused, string.Empty);
        }

        if (pinnedHost.Length == 0)
        {
            return new(ControlRoomPartTrust.Unpinned, address);
        }

        return string.Equals(carried.IdnHost, pinnedHost, StringComparison.OrdinalIgnoreCase) ? new(ControlRoomPartTrust.Pinned, address) : new(ControlRoomPartTrust.NotAtATrustedAddress, string.Empty);
    }

    async Task<DirectLinkState> Read(CancellationToken cancellationToken)
    {
        var state = await record.Read(cancellationToken);
        if (state.Stage == DirectLinkStage.NotConfigured || !Settings.AllowReenrollment)
        {
            return state;
        }

        var health = enrollment is IDirectEnrollmentVerifiesAfterRedeeming aware
            ? await aware.VerifyAtOnce(cancellationToken)
            : await enrollment.Verify(cancellationToken);
        if (health != DirectLinkHealth.Unrecoverable)
        {
            // A closed link that does not work is offered again, without being changed: the kernel may not have noticed yet that its enrollment was
            // revoked, and a person who made a new code in Cratis Direct must not be met by a page that is not there. Only a pasted code replaces it.
            return state.Stage == DirectLinkStage.Closed && health == DirectLinkHealth.Unreachable ? state with { Stage = DirectLinkStage.Redeemed } : state;
        }

        await record.Reopened(cancellationToken);
        logger.Reopened();
        return await record.Read(cancellationToken);
    }

    async Task<DirectAttemptResult?> Redeem(string code, string? endpoint, string? tunnel, CancellationToken cancellationToken)
    {
        var typed = string.IsNullOrWhiteSpace(endpoint) ? null : endpoint.Trim();

        // One pasted code can enroll the whole environment: a bundle carries the code of the Chronicle kernel and the code of the control room.
        // A plain code is the kernel's alone.
        if (!ControlRoomEnrollmentBundle.TryParse(code, out var bundle) || bundle.Kernel.Length == 0)
        {
            return DirectAttemptResult.CodeRefused;
        }

        // The control room's code names the authority the operator will trust and obey, so where it points is decided before anything is spent:
        // what the bundle says about itself is not taken on its word.
        var controlRoom = ControlRoomOf(bundle, tunnel, Settings.PinnedHost());
        if (controlRoom.Trust == ControlRoomPartTrust.Malformed)
        {
            return DirectAttemptResult.CodeRefused;
        }

        if (controlRoom.Trust == ControlRoomPartTrust.Refused)
        {
            logger.EndpointRefused();
            return DirectAttemptResult.EndpointRefused;
        }

        var result = await enrollment.Redeem(new(bundle.Kernel, typed, Settings.PinnedHost()), cancellationToken);
        if (result.Outcome == DirectRedemption.Redeemed)
        {
            await record.Redeemed(result.Endpoint, cancellationToken);
            logger.Redeemed();
            await SetUpControlRoom(bundle, controlRoom, result.CodeSpent, cancellationToken);
            return null;
        }

        logger.NotRedeemed(result.Outcome);
        return result.Outcome switch
        {
            DirectRedemption.Unreachable => DirectAttemptResult.Unreachable,
            DirectRedemption.EndpointNotAllowed => DirectAttemptResult.EndpointRefused,
            _ => DirectAttemptResult.CodeRefused
        };
    }

    async Task SetUpControlRoom(ControlRoomEnrollmentBundle bundle, ControlRoomPart controlRoom, bool kernelCodeSpent, CancellationToken cancellationToken)
    {
        if (!bundle.HasControlRoom)
        {
            return;
        }

        if (controlRoom.Trust == ControlRoomPartTrust.NotAtATrustedAddress)
        {
            logger.ControlRoomNotPinned();
            return;
        }

        // With no address set, the only thing that vouches for the control room's code is that it came with a code Chronicle's authority accepted.
        if (controlRoom.Trust == ControlRoomPartTrust.Unpinned && !kernelCodeSpent)
        {
            logger.ControlRoomNotProven();
            return;
        }

        if (controlRooms is null)
        {
            logger.ControlRoomNotSupported();
            return;
        }

        try
        {
            await controlRooms.Register(bundle.ControlRoom, controlRoom.Address, cancellationToken);
            logger.ControlRoomRegistered();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The link to Chronicle is made and must not be undone by this. Nothing of the exception is logged beyond its type, as it may carry the code.
            logger.ControlRoomNotRegistered(exception.GetType().Name);
        }
    }

    async Task<DirectAttemptResult> Connect(bool afterRedeeming, CancellationToken cancellationToken)
    {
        var health = afterRedeeming && enrollment is IDirectEnrollmentVerifiesAfterRedeeming aware
            ? await aware.VerifyAfterRedeeming(cancellationToken)
            : await enrollment.Verify(cancellationToken);
        if (health != DirectLinkHealth.Healthy)
        {
            logger.ConnectionFailed();
            return DirectAttemptResult.ConnectionFailed;
        }

        await record.Verified(cancellationToken);
        logger.Connected();
        return DirectAttemptResult.Connected;
    }

    /// <summary>
    /// A typed link endpoint can only confirm the address the code carries, which the kernel checks, so it needs to be an https address and, when the
    /// deployment pins a host, on that host.
    /// </summary>
    /// <param name="endpoint">The typed endpoint, or empty.</param>
    /// <returns>Whether it is allowed.</returns>
    bool EndpointAllowed(string? endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return true;
        }

        var pinned = Settings.PinnedHost();
        return Https(endpoint, out var uri) && (pinned.Length == 0 || string.Equals(uri.IdnHost, pinned, StringComparison.OrdinalIgnoreCase));
    }
}
