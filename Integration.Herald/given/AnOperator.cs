// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Cratis.Showrunner.Herald.Integration.given;

/// <summary>
/// An operator with an event store of its own on the kernel, which tells a product what to do by publishing events addressed to it.
/// </summary>
/// <param name="host">The running host.</param>
/// <param name="name">The name of the operator's store.</param>
public sealed class AnOperator(IHost host, EventStoreName name) : IAsyncDisposable
{
    /// <summary>
    /// Gets the name of the operator's store.
    /// </summary>
    public EventStoreName StoreName => name;

    /// <summary>
    /// Starts an operator with a unique store name.
    /// </summary>
    /// <param name="infrastructure">The kernel.</param>
    /// <returns>The running operator.</returns>
    public static async Task<AnOperator> Start(ChronicleInfrastructure infrastructure)
    {
        var name = new EventStoreName($"Operator-{Guid.NewGuid():N}");
        var builder = Host.CreateApplicationBuilder();
        builder.AddCratisChronicle(options =>
        {
            options.ConnectionString = new(infrastructure.ChronicleConnectionString);
            options.EventStore = name;
        });
        var host = builder.Build();
        await host.StartAsync();
        var anOperator = new AnOperator(host, name);
        await infrastructure.WaitForRegistration(await anOperator.Store(), $"Operator store {name} did not register.", TimeSpan.FromSeconds(30));
        return anOperator;
    }

    /// <summary>
    /// Publishes an event to a product, as its operator does: into the outbox, addressed to the product.
    /// </summary>
    /// <param name="product">The product, which is also the audience it receives under.</param>
    /// <param name="event">The event.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="InvalidOperationException">The operator's store refused the event.</exception>
    public async Task Publish(string product, object @event)
    {
        var store = await Store();
        using var audience = EventTags.Audience(product);
        var result = await store.GetEventSequence(EventSequenceId.Outbox).Append(product, @event);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException("The operator's store refused the event.");
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await host.StopAsync();
        host.Dispose();
    }

    Task<IEventStore> Store() => host.Services.GetRequiredService<IChronicleClient>().GetEventStore(name, EventStoreNamespaceName.Default);
}
