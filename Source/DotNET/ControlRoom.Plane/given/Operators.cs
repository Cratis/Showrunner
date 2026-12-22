// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Claims;
using Cratis.Arc.Authorization;

namespace Cratis.Showrunner.ControlRoom.Plane.given;

/// <summary>
/// The people the specifications run as.
/// </summary>
public static class Operators
{
    /// <summary>
    /// The role the specifications admit.
    /// </summary>
    public const string Role = "operator";

    /// <summary>
    /// Gets a person who may operate.
    /// </summary>
    public static ClaimsPrincipal Operator => new(new ClaimsIdentity([new Claim("sub", "an-operator"), new Claim(ClaimTypes.Role, Role)], "Specifications"));

    /// <summary>
    /// Gets a person who may not.
    /// </summary>
    public static ClaimsPrincipal Somebody => new(new ClaimsIdentity([new Claim("sub", "somebody")], "Specifications"));
}

/// <summary>
/// Admits the operators.
/// </summary>
public class AdmitOperators : IAuthorizationPolicy
{
    /// <inheritdoc/>
    public ValueTask<bool> IsAuthorized(AuthorizationPolicyContext context, CancellationToken cancellationToken) =>
        ValueTask.FromResult(context.Principal.IsInRole(Operators.Role));
}

/// <summary>
/// A current principal that does not change.
/// </summary>
/// <param name="principal">The principal.</param>
public class FixedPrincipal(ClaimsPrincipal principal) : ICurrentPrincipalAccessor
{
    /// <inheritdoc/>
    public ClaimsPrincipal? Current => principal;
}
#endif
