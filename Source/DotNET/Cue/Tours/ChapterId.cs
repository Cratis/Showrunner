// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Cue.Tours;

/// <summary>
/// The stable name of a chapter within a guided tour.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record ChapterId(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents an unset <see cref="ChapterId"/>.
    /// </summary>
    public static readonly ChapterId NotSet = new(string.Empty);

    /// <summary>
    /// Implicitly converts a <see cref="string"/> to a <see cref="ChapterId"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator ChapterId(string value) => new(value);
}
