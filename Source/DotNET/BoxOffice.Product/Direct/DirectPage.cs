// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// Renders the one-time setup page from the embedded template. Every message is constant: it never repeats what a person
/// typed or what a server answered.
/// </summary>
public static class DirectPage
{
    /// <summary>
    /// The one script on the page: when the form is sent it disables the button and says the product is connecting, so a
    /// person sees that something happens while Chronicle answers.
    /// </summary>
    public const string Script =
        "document.addEventListener('submit',function(e){var b=e.target.querySelector('button');if(b){b.disabled=true;b.textContent='Connecting...';}" +
        "var w=document.getElementById('working');if(w){w.hidden=false;}});";

    const string DefaultLinkHost = "link.cratis.direct";
    const string DefaultTunnelHost = "tunnel.cratis.direct";

    static readonly string _template = ReadTemplate();

    /// <summary>
    /// Gets the content security policy of the page. It allows only its own styles, the one <see cref="Script"/> by hash, and
    /// posting the form to itself.
    /// </summary>
    public static string ContentSecurityPolicy { get; } =
        $"default-src 'none'; style-src 'unsafe-inline'; script-src 'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Script)))}'; " +
        "form-action 'self'; frame-ancestors 'none'; base-uri 'none'";

    static string CodeField =>
        "<label for=\"code\">Enrollment code</label><textarea id=\"code\" name=\"code\" required maxlength=\"" + DirectConnection.MaximumCodeLength + "\" spellcheck=\"false\" autocomplete=\"off\"></textarea>";

    /// <summary>
    /// The optional code field offered while the link is redeemed but not working, so a new code made in Cratis Direct is never refused.
    /// </summary>
    static string ReplacementCodeField =>
        "<label for=\"code\">New enrollment code (only if you created a new one in Cratis Direct)</label><textarea id=\"code\" name=\"code\" maxlength=\"" + DirectConnection.MaximumCodeLength + "\" spellcheck=\"false\" autocomplete=\"off\"></textarea>";

    /// <summary>
    /// Renders the page.
    /// </summary>
    /// <param name="action">The path the form posts to.</param>
    /// <param name="token">The forgery token the form carries.</param>
    /// <param name="stage">How far the link has come, which decides what the form asks for.</param>
    /// <param name="attempt">What the last attempt came to, or <see langword="null"/> for a fresh page.</param>
    /// <param name="expectedHost">The host the deployment pins, or empty for none. The link field shows it as its placeholder, and Cratis Direct's own address when there is none.</param>
    /// <param name="askForLink">Whether the page offers a field for the link address: not when the deployment decides it.</param>
    /// <param name="askForTunnel">Whether the page offers a field for the tunnel address: not when the deployment decides it.</param>
    /// <returns>The HTML.</returns>
    public static string Render(string action, string token, DirectLinkStage stage, DirectAttemptResult? attempt, string expectedHost, bool askForLink = true, bool askForTunnel = true)
    {
        var done = attempt == DirectAttemptResult.Connected;
        var needsCode = stage == DirectLinkStage.NotConfigured && !done;
        var replaceable = stage == DirectLinkStage.Redeemed;
        var codeField = needsCode ? CodeField : string.Empty;
        if (replaceable)
        {
            codeField = ReplacementCodeField;
        }

        return Fill(
            Notice(attempt, stage),
            action,
            token,
            done,
            codeField,
            needsCode || replaceable ? EndpointFields(expectedHost, askForLink, askForTunnel) : string.Empty,
            needsCode ? "Connect" : "Try again");
    }

    /// <summary>
    /// Renders a page that carries the form again after a post whose form had expired.
    /// </summary>
    /// <param name="action">The path the form posts to.</param>
    /// <param name="token">A fresh forgery token for the form.</param>
    /// <param name="stage">How far the link has come, which decides what the form asks for.</param>
    /// <param name="expectedHost">The host the deployment pins, or empty for none.</param>
    /// <param name="askForLink">Whether the page offers a field for the link address.</param>
    /// <param name="askForTunnel">Whether the page offers a field for the tunnel address.</param>
    /// <returns>The HTML.</returns>
    public static string RenderExpired(string action, string token, DirectLinkStage stage, string expectedHost, bool askForLink = true, bool askForTunnel = true)
    {
        var needsCode = stage == DirectLinkStage.NotConfigured;
        return Fill(
            Error("This form had expired, so nothing was done. Paste the enrollment code again and select Connect."),
            action,
            token,
            false,
            needsCode ? CodeField : string.Empty,
            needsCode ? EndpointFields(expectedHost, askForLink, askForTunnel) : string.Empty,
            needsCode ? "Connect" : "Try again");
    }

    /// <summary>
    /// Renders a page that only says why the request was not answered, with no form.
    /// </summary>
    /// <param name="message">The constant message, as HTML.</param>
    /// <returns>The HTML.</returns>
    public static string RenderRefusal(string message) =>
        Fill(Error(message), string.Empty, string.Empty, true, string.Empty, string.Empty, string.Empty);

    static string Fill(string notice, string action, string token, bool hideForm, string codeField, string endpointField, string submit) =>
        _template
            .Replace("__CRATIS_DIRECT_NOTICE__", notice, StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_ACTION__", WebUtility.HtmlEncode(action), StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_TOKEN__", WebUtility.HtmlEncode(token), StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_FORM_ATTRIBUTES__", hideForm ? "hidden" : string.Empty, StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_CODE_FIELD__", codeField, StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_ENDPOINT_FIELD__", endpointField, StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_SUBMIT__", submit, StringComparison.Ordinal)
            .Replace("__CRATIS_DIRECT_SCRIPT__", Script, StringComparison.Ordinal);

    static string Notice(DirectAttemptResult? attempt, DirectLinkStage stage) => attempt switch
    {
        DirectAttemptResult.Connected => "<p class=\"notice success\">The product is connected to Cratis Direct. This page is now closed.</p>",
        DirectAttemptResult.NoCode => Error("Paste the enrollment code."),
        DirectAttemptResult.CodeRefused => Error("The enrollment code was not accepted. It may have expired or been used, or this application may not be allowed to redeem it. The application's log says which."),
        DirectAttemptResult.EndpointRefused => Error("The endpoint is not allowed."),
        DirectAttemptResult.Unreachable => Error("Chronicle could not be reached. Try again."),
        DirectAttemptResult.ConnectionFailed => Error("The code was accepted, but connecting to Cratis Direct failed. Try again; the code is not needed again."),
        DirectAttemptResult.TooManyAttempts => Error("Too many attempts. Wait a while and try again."),
        _ when stage == DirectLinkStage.Redeemed => "<p class=\"notice info\">The code was accepted, but connecting to Cratis Direct has not succeeded yet. Try again; the code is not needed again.</p>",
        _ => "<p class=\"info-text\">Create the code in Cratis Direct, under the product's environment, paste it here and select Connect. The code works once.</p>"
    };

    /// <summary>
    /// The fields for the addresses the deployment does not decide. They are optional: left empty, the address the code carries is used, which for
    /// Cratis Direct is the one the placeholder shows.
    /// </summary>
    /// <param name="expectedHost">The host the deployment pins, or empty for none.</param>
    /// <param name="askForLink">Whether to offer the link address.</param>
    /// <param name="askForTunnel">Whether to offer the tunnel address.</param>
    /// <returns>The HTML of the fields.</returns>
    static string EndpointFields(string expectedHost, bool askForLink, bool askForTunnel)
    {
        var link = askForLink
            ? "<label for=\"endpoint\">Link address (optional)</label><input id=\"endpoint\" name=\"endpoint\" type=\"text\" placeholder=\"https://" + WebUtility.HtmlEncode(expectedHost.Length > 0 ? expectedHost : DefaultLinkHost) + "\" spellcheck=\"false\" autocomplete=\"off\" />"
            : string.Empty;
        var tunnel = askForTunnel
            ? "<label for=\"tunnel\">Tunnel address (optional)</label><input id=\"tunnel\" name=\"tunnel\" type=\"text\" placeholder=\"https://" + DefaultTunnelHost + "\" spellcheck=\"false\" autocomplete=\"off\" />"
            : string.Empty;
        return link + tunnel;
    }

    static string Error(string message) => $"<p class=\"notice error\">{message}</p>";

    static string ReadTemplate()
    {
        using var stream = typeof(DirectPage).Assembly.GetManifestResourceStream("direct.html")
            ?? throw new InvalidOperationException("The embedded setup page is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
