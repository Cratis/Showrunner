// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Showrunner.Herald.Authoring;

/// <summary>
/// Log messages for <see cref="HeraldAuthoringWorker"/>.
/// </summary>
internal static partial class HeraldAuthoringWorkerLogging
{
    [LoggerMessage(LogLevel.Warning, "A round of Herald authoring's background work failed; the next round tries again")]
    internal static partial void RoundFailed(this ILogger<HeraldAuthoringWorker> logger, Exception exception);
}
