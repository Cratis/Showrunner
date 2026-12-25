// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// The options of the one-time page that links the product to its Chronicle with an enrollment code.
/// </summary>
public class DirectConnectionOptions
{
    /// <summary>
    /// The path of the one-time setup page.
    /// </summary>
    public const string DefaultPath = "/.cratis/showrunner/direct";

    /// <summary>
    /// Gets or sets a value indicating whether the setup page, and redemption from configuration, exist. It is off by
    /// default; while it is off the path does not exist and answers not found.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the path of the setup page.
    /// </summary>
    public string Path { get; set; } = DefaultPath;

    /// <summary>
    /// Gets or sets the subjects, as AuthProxy presents them, who may use the page. Nobody may use it while the list is
    /// empty: the first person to arrive never becomes the administrator.
    /// </summary>
    public IList<string> Administrators { get; set; } = [];

    /// <summary>
    /// Gets or sets whether the person is taken from the application's own authentication instead of the header the proxy sets. With it on, the page
    /// asks the default authentication scheme who is signed in and never reads the header itself, so a caller that reaches the application around the
    /// proxy cannot name itself an administrator. Turn it on wherever the application verifies forwarded identity, as an application run by Stage
    /// Manager with a signed hop does. Off by default, where the page trusts the header as the proxy sets it.
    /// </summary>
    public bool RequireVerifiedIdentity { get; set; }

    /// <summary>
    /// Gets or sets the one host the product may be linked to. A manually typed endpoint is only accepted when this is
    /// set and the endpoint is on this host over HTTPS; an endpoint carried by the code must be on it too.
    /// </summary>
    public string ExpectedEndpointHost { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the link to Cratis Direct, such as <c>https://link.cratis.direct</c>, when the deployment decides it. The code must
    /// carry this address's host, and the page does not ask for it. When empty the page offers a field, which shows the address of Cratis Direct as its
    /// placeholder and, left empty, uses the address the code carries. Set it in configuration or the environment, for example
    /// <c>BoxOfficeProduct__Direct__LinkEndpoint</c> where the options are bound from it.
    /// </summary>
    public string LinkEndpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the control plane's tunnel, such as <c>https://tunnel.cratis.direct</c>, when the deployment decides it. A bundle's
    /// control room must carry this address, and the page does not ask for it. When empty the page offers a field, which shows the address of Cratis
    /// Direct as its placeholder and, left empty, uses the address the bundle carries.
    /// </summary>
    public string TunnelEndpoint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the page may open again once the link has been closed or is stuck, which
    /// only happens when the link is also unrecoverable.
    /// </summary>
    public bool AllowReenrollment { get; set; }

    /// <summary>
    /// Gets or sets an enrollment code to redeem at startup without the page. Supply it from a secret store or the
    /// environment, never from a committed file. Redeeming it again once enrolled does nothing.
    /// </summary>
    public string EnrollmentCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how many attempts the page and the configured code may make in <see cref="AttemptWindow"/>.
    /// </summary>
    public int MaximumAttempts { get; set; } = 5;

    /// <summary>
    /// Gets or sets the window attempts are counted in.
    /// </summary>
    public TimeSpan AttemptWindow { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Gets or sets the name of the Secret, in the namespace this application runs in, that the control room's enrollment code is written to
    /// when a pasted bundle carries one. The Stage Manager's control room declares that Secret and redeems what is written to it.
    /// </summary>
    public string ControlRoomEnrollmentSecret { get; set; } = "direct-enrollment";

    /// <summary>
    /// Gets the host the link is pinned to: <see cref="ExpectedEndpointHost"/>, or else the host of <see cref="LinkEndpoint"/>.
    /// </summary>
    /// <returns>The host, or empty for none.</returns>
    public string PinnedHost()
    {
        if (ExpectedEndpointHost.Length > 0)
        {
            return ExpectedEndpointHost;
        }

        return Uri.TryCreate(LinkEndpoint, UriKind.Absolute, out var link) ? link.IdnHost : string.Empty;
    }
}
