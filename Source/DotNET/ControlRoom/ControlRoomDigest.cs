// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// A summary of the open findings that every heartbeat of the environment carries. The control plane compares it with the findings it believes are open, and asks for the
/// list only when they differ, so keeping hundreds of environments in step costs a few bytes a heartbeat.
/// </summary>
/// <param name="Count">How many findings are open.</param>
/// <param name="Hash">A hash of their keys and severities, which does not depend on their order.</param>
public record ControlRoomDigest(int Count, string Hash)
{
    /// <summary>
    /// Computes the digest of a set of findings.
    /// </summary>
    /// <param name="findings">The open findings.</param>
    /// <returns>The digest.</returns>
    public static ControlRoomDigest Of(IEnumerable<ControlRoomFinding> findings)
    {
        var lines = findings.Select(finding => finding.Key + "|" + finding.Severity).Order(StringComparer.Ordinal).ToList();
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))))[..16];
        return new(lines.Count, hash);
    }
}
