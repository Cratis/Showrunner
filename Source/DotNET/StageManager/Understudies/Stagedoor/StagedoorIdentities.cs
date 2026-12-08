// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Stagedoor.Client;

namespace Cratis.Showrunner.StageManager.Understudies.Stagedoor;

/// <summary>
/// Gives an Understudy the identity it signs its requests with: it enrolls with the code it was given the first time, keeps the identity in a Secret, and renews it when half
/// of its life has passed.
/// </summary>
/// <param name="cluster">The cluster.</param>
/// <param name="transport">The transport to Stagedoor's authority.</param>
/// <param name="time">The time provider.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class StagedoorIdentities(IUnderstudyCluster cluster, IEnrollmentTransport transport, TimeProvider time, ILogger<StagedoorIdentities> logger) : IStagedoorIdentities
{
    readonly ConcurrentDictionary<string, StoredIdentity> _loaded = new();

    /// <summary>
    /// Gets the name of the Secret an Understudy's identity is kept in.
    /// </summary>
    /// <param name="understudy">The name of the Understudy.</param>
    /// <returns>The name.</returns>
    public static string SecretNameOf(string understudy) => $"{understudy}-stagedoor";

    /// <inheritdoc/>
    public async Task<StoredIdentity?> GetAsync(Understudy understudy, CancellationToken cancellationToken)
    {
        if (understudy.Spec.Reporting?.Stagedoor is not { Endpoint.Length: > 0 } stagedoor)
        {
            return null;
        }

        var @namespace = understudy.Metadata.NamespaceProperty;
        var key = $"{@namespace}/{understudy.Metadata.Name}";
        var store = new SecretIdentityStore(cluster, @namespace, SecretNameOf(understudy.Metadata.Name), cancellationToken);
        var client = new StagedoorClient(transport, store, time);

        StoredIdentity? identity;
        if (!_loaded.ContainsKey(key))
        {
            identity = await store.Load();
            if (identity is null)
            {
                var code = string.IsNullOrEmpty(stagedoor.EnrollmentSecret) ? null : await cluster.GetSecretValueAsync(@namespace, stagedoor.EnrollmentSecret, "code", cancellationToken);
                if (string.IsNullOrWhiteSpace(code))
                {
                    return null;
                }

                var outcome = await client.Enroll(code.Trim(), "stage-manager", cancellationToken);
                logger.StagedoorEnrollment(understudy.Metadata.Name, outcome.ToString());
                identity = outcome == EnrollmentOutcome.Enrolled ? await store.Load() : null;
            }
        }
        else
        {
            var outcome = await client.RenewIfDue(cancellationToken);
            if (outcome != EnrollmentOutcome.NotDue)
            {
                logger.StagedoorRenewal(understudy.Metadata.Name, outcome.ToString());
            }

            identity = await store.Load();
        }

        if (identity is null || !SameHost(identity.Endpoint, stagedoor.Endpoint) || identity.Role != "stage-manager")
        {
            return null;
        }

        _loaded[key] = identity;
        return identity;
    }

    static bool SameHost(string enrolled, string configured) =>
        Uri.TryCreate(enrolled, UriKind.Absolute, out var first) &&
        Uri.TryCreate(configured, UriKind.Absolute, out var second) &&
        first.Scheme == Uri.UriSchemeHttps &&
        second.Scheme == Uri.UriSchemeHttps &&
        string.Equals(first.Authority, second.Authority, StringComparison.OrdinalIgnoreCase);
}
