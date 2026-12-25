// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.ControlRoom.Host;

/// <summary>
/// Maps the control plane's enrollment authority: the routes an environment's control room redeems its code and renews its certificate on.
/// </summary>
public static class ControlRoomEnrollmentEndpoints
{
    const int MaximumBytes = 16 * 1024;
    const int MaximumIdLength = 128;
    const int MaximumSecretLength = 256;

    /// <summary>
    /// Registers the enrollment authority. The caller registers an <see cref="IControlRoomAuthority"/>, an <see cref="IControlRoomEnrollments"/> and the
    /// <see cref="ControlRoomAuthorityOptions"/>.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <returns>The <see cref="IServiceCollection"/>, for chaining.</returns>
    public static IServiceCollection AddControlRoomEnrollment(this IServiceCollection services)
    {
        services.AddSingleton<ControlRoomEnrollmentAuthority>();
        return services;
    }

    /// <summary>
    /// Maps the routes <c>/federation/enrollment/authority</c>, <c>/federation/enrollment/redeem</c> and <c>/federation/enrollment/renew</c>, which are the ones an
    /// environment's control room expects of any authority whose code it holds.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The <see cref="IEndpointRouteBuilder"/>, for chaining.</returns>
    public static IEndpointRouteBuilder MapControlRoomEnrollment(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/federation/enrollment/authority", (IControlRoomAuthority authority) => Results.Bytes(authority.GetAuthority().RawData, "application/pkix-cert"));
        endpoints.MapPost(
            "/federation/enrollment/redeem",
            async (HttpContext http, ControlRoomEnrollmentAuthority enrollment) =>
            {
                var body = await Read<RedeemBody>(http);

                // An id or a secret longer than any this authority makes is not looked up, and is never written to a log.
                if (body is null || body.EnrollmentId is not { Length: > 0 and <= MaximumIdLength } || body.Secret is not { Length: > 0 and <= MaximumSecretLength } || Decode(body.Csr) is not { } csr)
                {
                    return Respond(ControlRoomIssuance.Refused(2));
                }

                return Respond(await enrollment.Redeem(body.EnrollmentId, body.Secret, csr, http.RequestAborted));
            });
        endpoints.MapPost(
            "/federation/enrollment/renew",
            async (HttpContext http, ControlRoomEnrollmentAuthority enrollment) =>
            {
                var body = await Read<RenewBody>(http);
                if (body is null || Decode(body.Csr) is not { } csr)
                {
                    return Respond(ControlRoomIssuance.Refused(2));
                }

                var certificate = http.Connection.ClientCertificate ?? await http.Connection.GetClientCertificateAsync(http.RequestAborted);
                return Respond(await enrollment.Renew(certificate, csr, http.RequestAborted));
            });
        return endpoints;
    }

    static IResult Respond(ControlRoomIssuance issuance)
    {
        var status = issuance.Outcome switch
        {
            0 => StatusCodes.Status200OK,
            1 => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };
        return Results.Json(issuance, JsonSerializerOptions.Web, statusCode: status);
    }

    static byte[]? Decode(string? value)
    {
        try
        {
            return value is null ? null : Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    static async Task<T?> Read<T>(HttpContext http)
        where T : class
    {
        // The length is often unknown: the enrollment client streams its JSON over HTTP/2 without a Content-Length.
        if (!http.Request.HasJsonContentType() || http.Request.ContentLength > MaximumBytes)
        {
            return null;
        }

        var buffer = new byte[MaximumBytes + 1];
        var read = await http.Request.Body.ReadAtLeastAsync(buffer, buffer.Length, false, http.RequestAborted);
        if (read > MaximumBytes)
        {
            return null;
        }

        // Read the way the framework reads JSON, so the charset of the request is honored.
        var original = http.Request.Body;
        await using var body = new MemoryStream(buffer, 0, read, false);
        http.Request.Body = body;
        try
        {
            return await http.Request.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, http.RequestAborted);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
        finally
        {
            http.Request.Body = original;
        }
    }

    sealed record RedeemBody(string? EnrollmentId, string? Secret, string? Csr);

    sealed record RenewBody(string? Csr);
}
