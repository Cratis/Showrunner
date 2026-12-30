// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Showrunner.Herald.Operator;

namespace Cratis.Showrunner.Herald;

/// <summary>
/// Represents how an application configures Herald.
/// </summary>
/// <remarks>
/// The sender, the mail server and its password come from here and nowhere else: they are never a command, an event
/// or a read model, and Herald never logs them.
/// </remarks>
public class HeraldOptions
{
    /// <summary>
    /// Gets or sets the folder holding the templates: <c>{kind}.json</c> declaring the values of an email and
    /// <c>{kind}.{language}.html</c> for each language. Required.
    /// </summary>
    public string TemplatesFolder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the folder holding the images the templates refer to as <c>cid:{file name}</c>. Optional when no
    /// template has an image.
    /// </summary>
    public string ImagesFolder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the language used when an email is not available in the language asked for. Defaults to <c>en</c>.
    /// </summary>
    public EmailLanguage DefaultLanguage { get; set; } = "en";

    /// <summary>
    /// Gets or sets who the emails come from. Required.
    /// </summary>
    public EmailSenderOptions Sender { get; set; } = new();

    /// <summary>
    /// Gets or sets the brand color and footer shared by every template.
    /// </summary>
    public EmailLookOptions Look { get; set; } = new();

    /// <summary>
    /// Gets or sets how emails leave the application. Defaults to <see cref="EmailTransportKind.Smtp"/>.
    /// </summary>
    public EmailTransportKind Transport { get; set; } = EmailTransportKind.Smtp;

    /// <summary>
    /// Gets or sets the mail server, used by <see cref="EmailTransportKind.Smtp"/>.
    /// </summary>
    public SmtpOptions Smtp { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether the application itself decides what an operator would, by replacing
    /// <see cref="OperatorOverrides"/> with the decisions it holds. It lets the application leave <see cref="Smtp"/> empty and give
    /// the mail server at run time; until it does, a send fails and is retried.
    /// </summary>
    public bool DecidedByApplication { get; set; }

    /// <summary>
    /// Gets or sets the folder <see cref="EmailTransportKind.Folder"/> writes <c>.eml</c> files to.
    /// </summary>
    public string PickupFolder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how failed deliveries are retried.
    /// </summary>
    public EmailRetryOptions Retry { get; set; } = new();

    /// <summary>
    /// Gets or sets how often Herald looks for queued emails that are due. Defaults to five seconds.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets or sets the event store namespace the facts are recorded in. Defaults to the default namespace.
    /// </summary>
    public EventStoreNamespaceName Namespace { get; set; } = EventStoreNamespaceName.Default;

    /// <summary>
    /// Gets or sets how an operator application may drive Herald. Nothing changes until it is configured.
    /// </summary>
    public HeraldOperatorOptions Operator { get; set; } = new();

    /// <summary>
    /// Gets or sets the event store the facts are recorded in. Defaults to <see cref="EventStoreName.NotSet"/>, which
    /// means the application's own event store: the one its Cratis or Chronicle setup registers. Set it only when Herald
    /// should record in another event store.
    /// </summary>
    public EventStoreName EventStore { get; set; } = EventStoreName.NotSet;
}
