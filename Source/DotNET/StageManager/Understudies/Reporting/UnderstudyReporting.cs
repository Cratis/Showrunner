// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// Where an Understudy publishes what happened to its backups so it reaches the operator of the product: the outbox of an event store of the Chronicle it backs up.
/// That Chronicle's link to the operator carries them; Stage Manager never dials, and nothing is exposed for the operator to call.
/// </summary>
/// <remarks>
/// One Chronicle often holds the event stores of several products, each connected to the operator on its own. <see cref="Routes"/> sends what is about an event store
/// to the outbox of the product that owns it. What is about no event store in particular, such as a failed job, goes to every destination.
/// </remarks>
public class UnderstudyReporting
{
    /// <summary>
    /// Gets or sets the event store whose outbox the facts are appended to, for what no route claims.
    /// </summary>
    [Description("The event store of the Chronicle whose outbox the facts no route claims are appended to. It is the one the link to the operator carries. May be empty when every event store has a route.")]
    public string EventStore { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the namespace of the event store.
    /// </summary>
    [Description("The namespace of the event store. Defaults to Default.")]
    public string Namespace { get; set; } = "Default";

    /// <summary>
    /// Gets or sets the inbox sequence the operator's requests arrive in.
    /// </summary>
    [Description("The event sequence of the Chronicle the link delivers the operator's requests into, such as inbox-direct. Needed to be asked for a file of a backup. Empty means requests are not read.")]
    public string InboxSequence { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the host the Understudy may send a requested file to.
    /// </summary>
    [Description("The only host the Understudy sends a requested file to, such as direct.cratis.io. The address in a request must be HTTPS on exactly this host, or the request is ignored. Needed to be asked for a file of a backup.")]
    public string TransferHost { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience the facts are addressed to.
    /// </summary>
    [Description("The audience the facts are addressed to, when the Chronicle's outbox is shared by more than one reader. Empty addresses no one in particular.")]
    public string OperatorAudience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the routes that send what is about some event stores to the outbox of another.
    /// </summary>
    [Description("Routes for a Chronicle that holds the event stores of more than one product: what is about the event stores of a route is appended to that route's outbox and its requests are read from its inbox. A backup of an event store no route names is reported to the destination above.")]
    public IList<UnderstudyReportRoute> Routes { get; set; } = [];

    /// <summary>
    /// Gets or sets how the facts reach Cratis Direct through Stagedoor, instead of through the outbox of a Chronicle.
    /// </summary>
    [Description("Report to Cratis Direct through Stagedoor: the Understudy signs its own requests and sends the facts and the files asked for to Direct, which never connects in. Needs no Chronicle. Facts then go only there; the event store and routes above are not used.")]
    public UnderstudyStagedoor? Stagedoor { get; set; }

    /// <summary>
    /// Gets the destination that reports what is about an event store.
    /// </summary>
    /// <param name="eventStore">The event store a backup belongs to, or empty when the fact is about none.</param>
    /// <returns>The destinations: one for an event store, every distinct one otherwise.</returns>
    public IReadOnlyList<ReportDestination> DestinationsFor(string? eventStore)
    {
        if (!string.IsNullOrEmpty(eventStore) && eventStore != "_")
        {
            var route = Routes.FirstOrDefault(candidate => candidate.EventStores.Contains(eventStore, StringComparer.Ordinal));
            if (route is not null)
            {
                return [route.ToDestination()];
            }

            return string.IsNullOrWhiteSpace(EventStore) ? [] : [Default()];
        }

        return All();
    }

    /// <summary>
    /// Gets every distinct destination.
    /// </summary>
    /// <returns>The destinations.</returns>
    public IReadOnlyList<ReportDestination> All()
    {
        var destinations = new List<ReportDestination>();
        if (!string.IsNullOrWhiteSpace(EventStore))
        {
            destinations.Add(Default());
        }

        foreach (var route in Routes)
        {
            var destination = route.ToDestination();
            if (!destinations.Contains(destination))
            {
                destinations.Add(destination);
            }
        }

        return destinations;
    }

    ReportDestination Default() => new(EventStore, string.IsNullOrWhiteSpace(Namespace) ? "Default" : Namespace, OperatorAudience, InboxSequence, TransferHost);
}
