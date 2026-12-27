// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Pulumi.Performances;

/// <summary>
/// A further service AuthProxy routes one path prefix to, next to the application, such as an OAuth authorization server that shares the application's public origin.
/// </summary>
public sealed class AuthProxyServiceArgs
{
    /// <summary>
    /// Gets a name for the service, unique within the proxy: lower-case letters and digits, starting with a letter.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the path prefix the service answers for, such as <c>/connect/authorize</c>.
    /// </summary>
    public required string PathPrefix { get; init; }

    /// <summary>
    /// Gets the address of the service.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// Gets the paths under the prefix served to callers without a session.
    /// </summary>
    public IList<string> AnonymousPaths { get; init; } = [];

    /// <summary>
    /// Gets the anonymous paths on which AuthProxy forwards the caller's Authorization header, unchanged and unchecked, for a service that validates it itself.
    /// </summary>
    public IList<string> PassCallerAuthorizationPaths { get; init; } = [];

    /// <summary>
    /// Gets whether the service is reached without choosing a tenant.
    /// </summary>
    public bool Tenantless { get; init; }

    /// <summary>
    /// Builds the spec of the service.
    /// </summary>
    /// <returns>The spec.</returns>
    internal Dictionary<string, object> ToSpec() =>
        SpecExtensions.NewSpec()
            .Put("name", Name)
            .Put("pathPrefix", PathPrefix)
            .Put("url", Url)
            .PutList("anonymousPaths", AnonymousPaths)
            .PutList("passCallerAuthorizationPaths", PassCallerAuthorizationPaths)
            .PutWhenTrue("tenantless", Tenantless);
}
