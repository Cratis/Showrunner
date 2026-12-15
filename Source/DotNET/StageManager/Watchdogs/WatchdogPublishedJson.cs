// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Watchdogs;

/// <summary>
/// The JSON context of <see cref="WatchdogPublished"/>.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(WatchdogPublished))]
internal sealed partial class WatchdogPublishedJson : JsonSerializerContext;
