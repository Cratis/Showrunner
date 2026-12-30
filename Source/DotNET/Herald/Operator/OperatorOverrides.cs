// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.DependencyInjection;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Holds what the operator decided: the overrides Herald resolves before the files shipped with the application and the
/// configuration. A removed override falls back to the file, and with no operator the layer is empty.
/// </summary>
/// <remarks>
/// The decisions are rebuilt from what the product recorded in its own event store, so they survive a restart and do not
/// need the operator to be reachable.
/// </remarks>
[Singleton]
public class OperatorOverrides
{
    volatile OperatorDecisions _decisions = OperatorDecisions.None;

    /// <summary>
    /// Gets the look the operator set, or <see langword="null" /> when it set none.
    /// </summary>
    public EmailLookOptions? Look => _decisions.Look;

    /// <summary>
    /// Gets the sender the operator set, or <see langword="null" /> when it set none.
    /// </summary>
    public EmailSenderOptions? Sender => _decisions.Sender;

    /// <summary>
    /// Gets the mail server the operator set, or <see langword="null" /> when it set none.
    /// </summary>
    public SmtpOptions? Server => _decisions.Server;

    /// <summary>
    /// Gets what the operator decided.
    /// </summary>
    public OperatorDecisions Decisions => _decisions;

    /// <summary>
    /// Finds the template the operator defined.
    /// </summary>
    /// <param name="kind">The kind of email.</param>
    /// <param name="language">The language.</param>
    /// <returns>The template, or <see langword="null" /> when the operator defined none.</returns>
    public TemplateOverride? Template(EmailKind kind, EmailLanguage language) =>
        _decisions.Templates.TryGetValue((kind.Value, language.Value), out var found) ? found : null;

    /// <summary>
    /// Replaces what the operator decided.
    /// </summary>
    /// <param name="decisions">The decisions.</param>
    public void Replace(OperatorDecisions decisions) => _decisions = decisions;
}
