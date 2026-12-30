// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Represents everything an operator decided that Herald uses before its own files and configuration.
/// </summary>
/// <param name="Templates">The templates, by kind and language.</param>
/// <param name="Look">The look, or <see langword="null" /> when the operator set none.</param>
/// <param name="Sender">The sender, or <see langword="null" /> when the operator set none.</param>
/// <param name="Server">The mail server, or <see langword="null" /> when the operator set none.</param>
public record OperatorDecisions(IReadOnlyDictionary<(string Kind, string Language), TemplateOverride> Templates, EmailLookOptions? Look, EmailSenderOptions? Sender, SmtpOptions? Server = null)
{
    /// <summary>
    /// Gets the decisions of an operator that decided nothing.
    /// </summary>
    public static OperatorDecisions None { get; } = new(new Dictionary<(string Kind, string Language), TemplateOverride>(), null, null, null);
}
