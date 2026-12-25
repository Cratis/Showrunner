// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Describes an email kind a product sends.
/// </summary>
/// <param name="Kind">The name of the kind, which is its template.</param>
/// <param name="Languages">The languages the kind has a template in.</param>
/// <param name="Values">The values the kind accepts.</param>
/// <param name="Requestable">Whether the operator may ask the product to send the kind.</param>
public record DeclaredEmailKind(string Kind, IReadOnlyList<DeclaredEmailLanguage> Languages, IReadOnlyList<DeclaredEmailValue> Values, bool Requestable);
