// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring;

/// <summary>
/// What the host needs to know about Herald's authoring slices.
/// </summary>
public static class HeraldAuthoring
{
    /// <summary>
    /// The name of the authorization policy of every command that changes what a product sends: defining and removing
    /// templates, setting the look and the sender, and requesting an email. Authorization is the host's: it registers a
    /// policy of this name, for example one that admits its administrators, either as an ASP.NET Core authorization policy
    /// or with <c>AddArcAuthorizationPolicy</c>. A host that does not register it can use none of the commands: nobody is
    /// admitted by default.
    /// </summary>
    public const string ManagePolicy = "Cratis.Showrunner.Herald.Authoring.Manage";

    /// <summary>
    /// The name of the authorization policy of every query: what a product declared, its templates, the outcomes of its
    /// emails, what it refused and the previews. A host that does not register it can read nothing.
    /// </summary>
    public const string ReadPolicy = "Cratis.Showrunner.Herald.Authoring.Read";
}
