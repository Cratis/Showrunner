// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What the operator decided for a product: the templates it defined, and the look and sender it set. A template that was
/// removed is not here, and the product's own is used again.
/// </summary>
/// <remarks>
/// It is a self-reducing read model over the stream of the product. It is what the operator decided, which the product
/// follows unless it refused: see <see cref="ProductEmailRefusals"/> for what it refused.
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Templates">The templates the operator defined.</param>
/// <param name="Looks">The looks the operator set, by environment.</param>
/// <param name="Senders">The senders the operator set, by environment.</param>
[ReadModel]
public record ProductEmailTemplates(Product Product, IEnumerable<OperatorTemplate> Templates, IEnumerable<OperatorLook> Looks, IEnumerable<OperatorSender> Senders)
{
    /// <summary>
    /// Observes what the operator decided for a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the current event store namespace.</param>
    /// <returns>What was decided, again every time it changes.</returns>
    [Authorize(Policy = HeraldAuthoring.ReadPolicy)]
    public static System.Reactive.Subjects.ISubject<IEnumerable<ProductEmailTemplates>> TemplatesForProduct(Product product, IReadModels readModels) =>
        readModels.Observe<ProductEmailTemplates>(templates => templates.Product == product);

    /// <summary>
    /// Finds the template the operator defined.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="kind">The kind of email.</param>
    /// <param name="language">The language.</param>
    /// <returns>The template, or <see langword="null"/> when the operator defined none.</returns>
    public OperatorTemplate? Find(string environment, string kind, string language) =>
        Templates.FirstOrDefault(template => template.Environment == environment && template.Kind == kind && template.Language == language);

    /// <summary>
    /// Takes a template in place of the one before it.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailTemplates Reduce(EmailTemplateDecided @event, ProductEmailTemplates? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var template = new OperatorTemplate(@event.Environment, @event.Kind, @event.Language, @event.Subject, @event.Preview, @event.Body, @event.RequestId);
        return state with { Templates = [.. state.Templates.Where(held => !held.IsFor(@event.Environment, @event.Kind, @event.Language)), template] };
    }

    /// <summary>
    /// Stops holding a template.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailTemplates Reduce(EmailTemplateRemovalDecided @event, ProductEmailTemplates? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Templates = [.. state.Templates.Where(held => !held.IsFor(@event.Environment, @event.Kind, @event.Language))] };
    }

    /// <summary>
    /// Takes a look in place of the one before it.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailTemplates Reduce(EmailLookDecided @event, ProductEmailTemplates? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Looks = [.. state.Looks.Where(held => held.Environment != @event.Environment), new OperatorLook(@event.Environment, @event.BrandColor, @event.Footer, @event.RequestId)] };
    }

    /// <summary>
    /// Takes a sender in place of the one before it.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductEmailTemplates Reduce(EmailSenderDecided @event, ProductEmailTemplates? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Senders = [.. state.Senders.Where(held => held.Environment != @event.Environment), new OperatorSender(@event.Environment, @event.DisplayName, @event.Address, @event.ReplyTo, @event.RequestId)] };
    }

    /// <summary>
    /// Gets what is held before anything is decided.
    /// </summary>
    /// <param name="context">The event context, which names the product.</param>
    /// <returns>The empty state.</returns>
    public static ProductEmailTemplates Empty(EventContext context) => new(new Product(context.EventSourceId.Value), [], [], []);
}
