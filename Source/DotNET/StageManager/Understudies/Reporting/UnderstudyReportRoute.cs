// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Sends what is about some event stores of a shared Chronicle to the outbox, and reads the requests from the inbox, of the product that owns them.
/// </summary>
public class UnderstudyReportRoute
{
    /// <summary>
    /// Gets or sets the event stores the route covers.
    /// </summary>
    [Required]
    [Description("The names of the event stores of the Chronicle that belong to this route's product, such as Studio, StudioAdmin and StudioLobby.")]
    public IList<string> EventStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the event store whose outbox the facts are appended to.
    /// </summary>
    [Required]
    [Description("The event store of the Chronicle whose outbox the facts are appended to: the one the product's link to the operator carries.")]
    public string EventStore { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the namespace of that event store.
    /// </summary>
    [Description("The namespace of the event store. Defaults to Default.")]
    public string Namespace { get; set; } = "Default";

    /// <summary>
    /// Gets or sets the inbox sequence the operator's requests arrive in.
    /// </summary>
    [Description("The event sequence the link delivers the operator's requests into. Empty means requests are not read.")]
    public string InboxSequence { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the host a requested file may be sent to.
    /// </summary>
    [Description("The only host a requested file is sent to. Empty means requests are not answered.")]
    public string TransferHost { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience the facts are addressed to.
    /// </summary>
    [Description("The audience the facts are addressed to. Empty addresses no one in particular.")]
    public string OperatorAudience { get; set; } = string.Empty;

    /// <summary>
    /// Describes the route as a destination.
    /// </summary>
    /// <returns>The destination.</returns>
    public ReportDestination ToDestination() => new(EventStore, string.IsNullOrWhiteSpace(Namespace) ? "Default" : Namespace, OperatorAudience, InboxSequence, TransferHost);
}
