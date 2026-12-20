// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The path Ante's pages are served under on the application's public host. AuthProxy routes it to Ante for a signed-in
/// person, also one who has no organization yet, which is who the lobby is for.
/// </summary>
public static class LobbyPath
{
    /// <summary>
    /// The path, without a trailing slash.
    /// </summary>
    public const string Value = "/lobby";

    /// <summary>
    /// Places an address of a file Ante serves, such as <c>/brand/logo.svg</c>, under the lobby's path. An https address is
    /// left as it is.
    /// </summary>
    /// <param name="address">The address as given in the spec.</param>
    /// <returns>The address the browser loads.</returns>
    public static string Of(string address) =>
        address.StartsWith('/') && !address.StartsWith("//", StringComparison.Ordinal) ? $"{Value}{address}" : address;
}
