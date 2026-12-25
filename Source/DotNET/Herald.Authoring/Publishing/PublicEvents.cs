// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Publishing;

/// <summary>
/// Turns what an operator decided into the public events a product receives. Each method is one row of the mapping table in
/// the authoring documentation: every field crosses unchanged, and nothing is added.
/// </summary>
public static class PublicEvents
{
    /// <summary>
    /// Maps a template being defined.
    /// </summary>
    /// <param name="event">The private event.</param>
    /// <returns>The public event.</returns>
    public static EmailTemplateDefined For(EmailTemplateDecided @event) =>
        new(@event.Environment, @event.Kind, @event.Language, @event.Subject, @event.Preview, @event.Body, @event.RequestId);

    /// <summary>
    /// Maps a template being removed.
    /// </summary>
    /// <param name="event">The private event.</param>
    /// <returns>The public event.</returns>
    public static EmailTemplateRemoved For(EmailTemplateRemovalDecided @event) =>
        new(@event.Environment, @event.Kind, @event.Language);

    /// <summary>
    /// Maps the look being set.
    /// </summary>
    /// <param name="event">The private event.</param>
    /// <returns>The public event.</returns>
    public static EmailLookSet For(EmailLookDecided @event) =>
        new(@event.Environment, @event.BrandColor, @event.Footer, @event.RequestId);

    /// <summary>
    /// Maps the sender being set.
    /// </summary>
    /// <param name="event">The private event.</param>
    /// <returns>The public event.</returns>
    public static EmailSenderSet For(EmailSenderDecided @event) =>
        new(@event.Environment, @event.DisplayName, @event.Address, @event.ReplyTo, @event.RequestId);

    /// <summary>
    /// Maps an email being requested.
    /// </summary>
    /// <param name="event">The private event.</param>
    /// <returns>The public event.</returns>
    public static EmailRequested For(EmailRequestDecided @event) =>
        new(@event.RequestId, @event.Environment, @event.Kind, @event.Recipient, @event.RecipientName, @event.Language, @event.Values);
}
