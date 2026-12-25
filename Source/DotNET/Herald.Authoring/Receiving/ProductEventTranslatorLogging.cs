// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Authoring.Receiving;

/// <summary>
/// Log messages for <see cref="ProductEventTranslator"/>.
/// </summary>
internal static partial class ProductEventTranslatorLogging
{
    [LoggerMessage(LogLevel.Warning, "Not recording '{EventType}' from '{ProductStore}': it is not an event a product publishes to its operator")]
    internal static partial void NotAnEventFromTheProduct(this ILogger<ProductEventTranslator> logger, string eventType, EventStoreName productStore);

    [LoggerMessage(LogLevel.Debug, "'{EventType}' of product '{Product}' from '{ProductStore}' is already recorded")]
    internal static partial void AlreadyRecorded(this ILogger<ProductEventTranslator> logger, string eventType, EventSourceId product, EventStoreName productStore);
}
