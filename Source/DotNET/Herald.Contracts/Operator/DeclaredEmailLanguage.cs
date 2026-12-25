// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Describes a language an email kind has a template in.
/// </summary>
/// <param name="Language">The language, as a culture name such as <c>nb-NO</c>.</param>
/// <param name="HasSubject">Whether the template has a subject.</param>
/// <param name="HasPreview">Whether the template has a preview text.</param>
public record DeclaredEmailLanguage(string Language, bool HasSubject, bool HasPreview);
