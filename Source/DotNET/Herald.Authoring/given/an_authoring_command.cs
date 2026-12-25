// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Security.Claims;
using Cratis.Arc.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Showrunner.Herald.Authoring.given;

/// <summary>
/// A command scenario for an authoring command, run as an operator the host's policy admits unless the specification says
/// otherwise.
/// </summary>
/// <typeparam name="TCommand">The command type.</typeparam>
[Collection(ChronicleSpecs.Collection)]
public class an_authoring_command<TCommand> : Specification
    where TCommand : class
{
    protected CommandScenario<TCommand> _scenario;
    protected CommandResult _result;

    /// <summary>
    /// Gets the principal the command runs as: an operator, signed in.
    /// </summary>
    protected virtual ClaimsPrincipal Principal => Operators.Operator;

    void Establish()
    {
        _scenario = new();
        _scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(Principal));
        _scenario.Services.AddArcAuthorizationPolicy<AdmitOperators>(HeraldAuthoring.ManagePolicy);
    }

    void Destroy() => _scenario.Dispose();
}
#endif
