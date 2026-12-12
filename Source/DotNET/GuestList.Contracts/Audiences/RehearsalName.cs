// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.GuestList.Contracts.Audiences;

/// <summary>
/// The name of a rehearsal: a stage inside the production deployment that the application declares, for example
/// <c>Staging</c>. A name starts with a letter and holds letters, digits and hyphens, up to 32 characters, and is never
/// <c>Production</c> or <c>Main</c>. Names compare without regard to case. It is empty (<see cref="NotSet"/>) for every
/// level except <see cref="AudienceLevel.Rehearsal"/>; no rehearsal means production.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record RehearsalName(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// The longest a rehearsal name can be.
    /// </summary>
    public const int MaxLength = 32;

    /// <summary>
    /// Represents an unset <see cref="RehearsalName"/>: production.
    /// </summary>
    public static readonly RehearsalName NotSet = new(string.Empty);

    /// <summary>
    /// Gets the names that can never name a rehearsal.
    /// </summary>
    public static readonly IReadOnlyList<string> Reserved = ["Production", "Main"];

    /// <summary>
    /// Gets the form the rehearsal is recorded under, which is the same for every spelling of the name: lowercase.
    /// </summary>
    public string Key => Value.ToLowerInvariant();

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="RehearsalName"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator RehearsalName(string value) => new(value);

    /// <summary>
    /// Gets whether a text is a valid rehearsal name.
    /// </summary>
    /// <param name="name">The text.</param>
    /// <returns><see langword="true"/> when it is; otherwise <see langword="false"/>.</returns>
    public static bool IsValidName(string? name) =>
        name is { Length: > 0 and <= MaxLength } &&
        char.IsAsciiLetter(name[0]) &&
        name.All(character => char.IsAsciiLetterOrDigit(character) || character == '-') &&
        !Reserved.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets whether two names name the same rehearsal, without regard to case. An absent name is <see cref="NotSet"/>.
    /// </summary>
    /// <param name="first">The first name.</param>
    /// <param name="second">The second name.</param>
    /// <returns><see langword="true"/> when they name the same rehearsal, or both name none.</returns>
    public static bool AreSame(RehearsalName? first, RehearsalName? second) =>
        string.Equals(first?.Value ?? string.Empty, second?.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase);
}
