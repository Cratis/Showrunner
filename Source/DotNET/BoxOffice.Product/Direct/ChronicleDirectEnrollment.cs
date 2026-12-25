// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.Federation;
using Cratis.Showrunner.BoxOffice.Offering;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// Redeems an enrollment code on the product's own Chronicle kernel through <see cref="IChronicleClient.Federation"/>.
/// The kernel keeps the certificate it is issued, renews it and dials the authority itself, so the product stores no
/// credentials and the only thing it records is the link's state.
/// </summary>
/// <remarks>
/// <para>
/// The Chronicle principal of the application must be allowed to redeem: it must be an administrator, or be listed in the
/// kernel setting <c>Federation:Enrollment:Applications</c>.
/// </para>
/// <para>
/// The kernel answers every failure to redeem the same way, whether the code is wrong, expired or already used, or the
/// authority is unreachable, wrong or refusing, so that it does not tell what an address can reach. An answer from the kernel
/// is therefore <see cref="DirectRedemption.Refused"/>, and <see cref="DirectRedemption.Unreachable"/> means the
/// kernel itself could not be reached (a transport failure, not an answer). The code is never logged and is never part of an exception message this class makes.
/// </para>
/// <para>
/// An enrolled kernel connects to Direct only when it has been told which event store the link feeds, so the kernel is told
/// as soon as it is enrolled, which includes the attempts that find it enrolled already, with the product's own event store and
/// the first operator store as the source. It is idempotent on the kernel, and it never fails the redemption: a kernel that
/// cannot be told (an older one, or one that is configured with <c>Federation:Dial</c> itself) is logged and left as it is.
/// </para>
/// <para>
/// <see cref="Verify"/> reads the kernel's enrollment status and reports the link as healthy only when the kernel says it is
/// <see cref="FederationEnrollmentStatus.Connected"/> and has a <see cref="FederationEnrollmentStatus.LastExchange"/>, which
/// is proof of a successful exchange over the link. A kernel that has not exchanged anything yet is given
/// <see cref="ConnectionPatience"/> to make its first exchange; its <see cref="FederationEnrollmentStatus.LastError"/> is logged
/// (the kernel scrubs it of secrets) but never returned to the caller.
/// </para>
/// </remarks>
/// <param name="client">The <see cref="IChronicleClient"/> of the product.</param>
/// <param name="eventStore">The <see cref="BoxOfficeEventStore"/> that names the product's event store.</param>
/// <param name="boxOffice">The <see cref="BoxOfficeOptions"/>, whose first operator store names the source Direct's events arrive as.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public class ChronicleDirectEnrollment(
    IChronicleClient client,
    BoxOfficeEventStore eventStore,
    IOptions<BoxOfficeOptions> boxOffice,
    ILogger<ChronicleDirectEnrollment> logger) : IDirectEnrollment, IDirectEnrollmentVerifiesAfterRedeeming
{
    const string CodePrefix = "cfe1.";
    const int MaximumReasonLength = 200;
    static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Gets how long to wait for the first exchange of a kernel that is enrolled but has not exchanged anything yet.
    /// </summary>
    public TimeSpan ConnectionPatience { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets how long one call to the kernel, reading its status or telling it to dial, may take before it counts as not answered.
    /// </summary>
    public TimeSpan CallDeadline { get; init; } = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    public async Task<DirectRedemptionResult> Redeem(DirectEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var status = await TryGetStatus(cancellationToken);
        if (status is { Enrolled: true, Expired: false, Denied: false })
        {
            // The kernel holds credentials, but only the authority knows whether it still honours them: after the enrollment was revoked
            // and a new one made, the kernel still reports itself enrolled until it next dials. A code a person pastes is a deliberate
            // replacement, so it is tried first. When it is not accepted (a code that was spent already, by a code file or an earlier
            // attempt) the kernel is left as it was and goes on with what it holds.
            if (EndpointAllowedBeforeRedeeming(request))
            {
                try
                {
                    return await RedeemCode(request, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.ReplacementNotAccepted(exception.GetType().Name);
                }
            }

            logger.AlreadyEnrolled();
            if (!OnAllowedHost(request, status.Endpoint))
            {
                return new(DirectRedemption.EndpointNotAllowed);
            }

            await TellTheKernelToDial(cancellationToken);
            return new(DirectRedemption.Redeemed, status.Endpoint, false);
        }

        if (!EndpointAllowedBeforeRedeeming(request))
        {
            return new(DirectRedemption.EndpointNotAllowed);
        }

        try
        {
            return await RedeemCode(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (KernelNotReached(exception))
        {
            logger.RedemptionNotReachable(exception.GetType().Name);
            return new(DirectRedemption.Unreachable);
        }
        catch (Exception exception)
        {
            // The kernel answered, and a failed command is thrown whatever the reason, so this is the uniform refusal.
            logger.RedemptionRefused(exception.GetType().Name, ReasonOf(exception, request.Code));
            return new(DirectRedemption.Refused);
        }
    }

    /// <inheritdoc/>
    public Task<DirectLinkHealth> VerifyAtOnce(CancellationToken cancellationToken) => VerifyLink(false, false, cancellationToken);

    /// <inheritdoc/>
    public Task<DirectLinkHealth> Verify(CancellationToken cancellationToken) => VerifyLink(false, true, cancellationToken);

    /// <inheritdoc/>
    public Task<DirectLinkHealth> VerifyAfterRedeeming(CancellationToken cancellationToken) => VerifyLink(true, true, cancellationToken);

    static string Reason(string lastError)
    {
        var reason = lastError.ReplaceLineEndings(" ").Trim();
        if (reason.Length == 0)
        {
            return "none reported";
        }

        return reason.Length > MaximumReasonLength ? reason[..MaximumReasonLength] : reason;
    }

    /// <summary>
    /// Gets what the kernel said, so the log can tell an authorization refusal from a refusal by the authority. The code is a one-time secret,
    /// so it is never part of what is logged, and the text is cut short.
    /// </summary>
    /// <param name="exception">The refusal.</param>
    /// <param name="code">The code that was redeemed.</param>
    /// <returns>The reason.</returns>
    static string ReasonOf(Exception exception, string code)
    {
        var reason = code.Length == 0 ? exception.Message : exception.Message.Replace(code, "***", StringComparison.Ordinal);
        return reason.Length <= 400 ? reason : reason[..400];
    }

    static bool KernelNotReached(Exception exception) =>
        exception is HttpRequestException or IOException or TimeoutException or OperationCanceledException
            or RpcException { StatusCode: StatusCode.Unavailable or StatusCode.DeadlineExceeded };

    static bool OnAllowedHost(DirectEnrollmentRequest request, string endpoint) =>
        request.ExpectedHost.Length == 0 ||
        (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttps &&
            string.Equals(uri.IdnHost, request.ExpectedHost, StringComparison.OrdinalIgnoreCase));

    static Uri? EndpointOf(string code)
    {
        // The code is one string carrying the endpoint of the authority. Reading it here lets the product refuse an
        // endpoint before the kernel connects to it; the kernel still checks what it connects to.
        var trimmed = code.Trim();
        if (!trimmed.StartsWith(CodePrefix, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            var base64 = trimmed[CodePrefix.Length..].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            return document.RootElement.TryGetProperty("e", out var endpoint) &&
                Uri.TryCreate(endpoint.GetString(), UriKind.Absolute, out var uri)
                    ? uri
                    : null;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    bool EndpointAllowedBeforeRedeeming(DirectEnrollmentRequest request)
    {
        var typed = string.IsNullOrWhiteSpace(request.Endpoint) ? null : request.Endpoint.Trim();
        if (request.ExpectedHost.Length == 0 && typed is null)
        {
            // Nothing to enforce here; the kernel's own endpoint policy applies.
            return true;
        }

        var carried = EndpointOf(request.Code);
        if (carried is null)
        {
            // An endpoint that cannot be read cannot be checked, so it is refused rather than trusted.
            logger.EndpointNotReadable();
            return false;
        }

        // The kernel redeems against the endpoint the code carries; it takes no other. An endpoint typed by hand can
        // therefore only confirm it, never replace it.
        return OnAllowedHost(request, carried.ToString()) &&
            (typed is null || (Uri.TryCreate(typed, UriKind.Absolute, out var typedUri) && typedUri.Authority.Equals(carried.Authority, StringComparison.OrdinalIgnoreCase)));
    }

    async Task<DirectRedemptionResult> RedeemCode(DirectEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var redemption = await client.Federation.Redeem(request.Code, cancellationToken);
        if (!OnAllowedHost(request, redemption.Endpoint))
        {
            // Only reachable when the kernel could not tell the code's endpoint beforehand; the kernel is
            // enrolled by now, and the next attempt meets the same check through its status.
            logger.EndpointNotAllowedAfterRedeeming();
            return new(DirectRedemption.EndpointNotAllowed);
        }

        await TellTheKernelToDial(cancellationToken);
        return new(DirectRedemption.Redeemed, redemption.Endpoint);
    }

    async Task<DirectLinkHealth> VerifyLink(bool afterRedeeming, bool wait, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + ConnectionPatience;
        var told = false;
        while (true)
        {
            var status = await TryGetStatus(cancellationToken);
            if (status is null)
            {
                return DirectLinkHealth.Unreachable;
            }

            if (!status.Enrolled || status.Expired)
            {
                logger.EnrollmentLost(status.Enrolled, status.Expired);
                return DirectLinkHealth.Unrecoverable;
            }

            if (status.Denied && !afterRedeeming)
            {
                // The authority refuses this kernel's link, as it does when the enrollment was revoked: waiting does not help, a new code does.
                logger.LinkDenied();
                return DirectLinkHealth.Unrecoverable;
            }

            if (!told)
            {
                // A kernel enrolled before the page could tell it to dial, or that lost what it was told, connects again from this.
                told = true;
                await TellTheKernelToDial(cancellationToken);
            }

            if (status.Connected && status.LastExchange is not null)
            {
                return DirectLinkHealth.Healthy;
            }

            // Only a kernel that has never exchanged is given time: it dials after it is enrolled. A kernel that has
            // exchanged before and is not connected now has lost the link, and waiting would only slow the caller.
            if ((status.LastExchange is not null && !status.Denied) || !wait || DateTimeOffset.UtcNow >= deadline)
            {
                logger.NotConnected(Reason(status.LastError));
                return DirectLinkHealth.Unreachable;
            }

            await Task.Delay(_pollInterval, cancellationToken);
        }
    }

    CancellationTokenSource Deadline(CancellationToken cancellationToken)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(CallDeadline);
        return deadline;
    }

    async Task<FederationEnrollmentStatus?> TryGetStatus(CancellationToken cancellationToken)
    {
        try
        {
            using var deadline = Deadline(cancellationToken);
            return await client.Federation.GetStatus(deadline.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.StatusNotAvailable(exception.GetType().Name);
            return null;
        }
    }

    async Task TellTheKernelToDial(CancellationToken cancellationToken)
    {
        try
        {
            using var deadline = Deadline(cancellationToken);
            await client.Federation.ConfigureDial(
                eventStore.Name.Value,
                boxOffice.Value.OperatorStores.First().Value,
                cancellationToken: deadline.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.KernelCouldNotBeToldToDial(exception.GetType().Name);
        }
    }
}
