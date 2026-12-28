// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.ControlRoom.Plane.Environments;

/// <summary>
/// The person operating, as the environment will record them: by their subject, which the environment hashes before it writes it anywhere.
/// </summary>
/// <param name="principals">The current principal.</param>
public class ControlRoomOperator(ICurrentPrincipalAccessor principals)
{
    /// <summary>
    /// Gets a value indicating whether an agent acts for the signed-in person. An agent has a delegated token, which carries an <c>act</c> claim (RFC 8693) that names it.
    /// A write is a person's decision, so an agent may not issue a grant that writes.
    /// </summary>
    public bool IsAgent => !string.IsNullOrWhiteSpace(principals.Current?.FindFirst("act")?.Value);

    /// <summary>
    /// Gets the agent that acts for the signed-in person, or empty when a person acts directly.
    /// </summary>
    public string Agent => principals.Current?.FindFirst("act")?.Value ?? string.Empty;

    /// <summary>
    /// Gets the subject of the signed-in person.
    /// </summary>
    public string Subject
    {
        get
        {
            foreach (var type in new[] { "sub", System.Security.Claims.ClaimTypes.NameIdentifier })
            {
                var value = principals.Current?.FindFirst(type)?.Value;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return "unknown";
        }
    }
}
