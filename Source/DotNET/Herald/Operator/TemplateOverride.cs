// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Represents a template an operator defined for an email kind in a language.
/// </summary>
/// <param name="Subject">The subject.</param>
/// <param name="Preview">The preview text; empty for none.</param>
/// <param name="Body">The body.</param>
public record TemplateOverride(string Subject, string Preview, string Body);
