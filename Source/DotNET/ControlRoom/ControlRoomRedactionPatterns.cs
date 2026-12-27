// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// What <see cref="ControlRoomRedactor"/> looks for. Each pattern names the part it keeps (<c>head</c>, <c>tail</c>) and the part it masks (<c>secret</c>).
/// </summary>
internal static partial class ControlRoomRedactionPatterns
{
    /// <summary>A PEM private key.</summary>
    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?-----END [A-Z ]*PRIVATE KEY-----", RegexOptions.ExplicitCapture, 1000)]
    internal static partial Regex PrivateKey { get; }

    /// <summary>The password of scheme://user:password@host. The rest stays readable.</summary>
    [GeneratedRegex(@"(?<head>[a-zA-Z][a-zA-Z0-9+.\-]*://[^\s:/@]+:)(?<secret>[^\s@/]+)(?<tail>@)", RegexOptions.ExplicitCapture, 1000)]
    internal static partial Regex ConnectionString { get; }

    /// <summary>A bearer token.</summary>
    [GeneratedRegex(@"(?<head>\bBearer\s+)(?<secret>[A-Za-z0-9\-._~+/]+=*)", RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase, 1000)]
    internal static partial Regex Bearer { get; }

    /// <summary>A JSON web token.</summary>
    [GeneratedRegex(@"\beyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]*", RegexOptions.ExplicitCapture, 1000)]
    internal static partial Regex JsonWebToken { get; }

    /// <summary>A value named like a secret: password=..., "token": "...", api-key: ...</summary>
    [GeneratedRegex(@"(?<head>\b[A-Za-z0-9_.\-]*(?:password|passwd|pwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key)[A-Za-z0-9_.\-]*[""']?\s*[=:]\s*[""']?)(?<secret>[^\s""',;&]+)", RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase, 1000)]
    internal static partial Regex NamedSecret { get; }

    /// <summary>A cloud access key or a GitHub token.</summary>
    [GeneratedRegex(@"\b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\bgh[pousr]_[A-Za-z0-9]{30,}\b", RegexOptions.ExplicitCapture, 1000)]
    internal static partial Regex CloudKey { get; }

    /// <summary>The name of a field that holds a secret.</summary>
    [GeneratedRegex(@"password|passwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key|connection[_\-]?string", RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase, 1000)]
    internal static partial Regex SecretName { get; }
}
