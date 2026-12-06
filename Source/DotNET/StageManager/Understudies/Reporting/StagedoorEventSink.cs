// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;
using Cratis.Showrunner.StageManager.Understudies.Stagedoor;

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Sends the facts of an Understudy that reports through Stagedoor to Cratis Direct. A fact that cannot be sent is thrown, so the reporter sends it again on its next pass.
/// </summary>
/// <param name="identities">The identities.</param>
/// <param name="gateway">The gateway.</param>
[Singleton]
public class StagedoorEventSink(IStagedoorIdentities identities, IStagedoorGateway gateway) : IUnderstudyEventSink
{
    /// <inheritdoc/>
    public async Task PublishAsync(Understudy understudy, UnderstudyFact fact, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting?.Stagedoor is null)
        {
            return;
        }

        var identity = await identities.GetAsync(understudy, cancellationToken)
            ?? throw new InvalidOperationException("The Understudy is not enrolled with Stagedoor yet.");
        await gateway.SendFactAsync(identity, fact, cancellationToken);
    }
}
