// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Report;

/// <summary>
/// One open finding in a <see cref="WatchdogReport"/>.
/// </summary>
/// <param name="Key">The stable key of the finding.</param>
/// <param name="Severity">The severity: <c>Information</c>, <c>Warning</c> or <c>Critical</c>.</param>
/// <param name="Summary">What was found, already redacted by the checks.</param>
/// <param name="FirstSeen">When the finding was first seen.</param>
public sealed record ReportedFinding(string Key, string Severity, string Summary, DateTimeOffset FirstSeen);
