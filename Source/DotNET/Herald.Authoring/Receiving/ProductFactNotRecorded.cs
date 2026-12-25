// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;

namespace Cratis.Showrunner.Herald.Authoring.Receiving;

/// <summary>
/// The exception that is thrown when the event log refuses the private fact of what a product reported. It fails the
/// partition, so Chronicle delivers the event again instead of what the product reported being lost.
/// </summary>
/// <param name="factType">The type of private fact that was refused.</param>
/// <param name="product">The product it is about.</param>
/// <param name="namespace">The namespace whose event log refused it.</param>
/// <param name="result">The result of the append.</param>
public class ProductFactNotRecorded(Type factType, EventSourceId product, EventStoreNamespaceName @namespace, AppendResult result)
    : Exception($"The event log in namespace '{@namespace}' refused '{factType.Name}' for product '{product}' with {result.Errors.Count()} error(s), {result.ConstraintViolations.Count()} constraint violation(s) and {(result.HasConcurrencyViolations ? "a" : "no")} concurrency violation.");
