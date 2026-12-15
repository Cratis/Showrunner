// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;

namespace Cratis.Showrunner.Watchdog.Contracts.Report;

/// <summary>
/// Reads and writes a <see cref="WatchdogReport"/> as JSON without reflection, so the native watchdog job can use it.
/// </summary>
public static class WatchdogReportJson
{
    /// <summary>
    /// Writes a report.
    /// </summary>
    /// <param name="report">The report.</param>
    /// <returns>The JSON.</returns>
    public static string Serialize(WatchdogReport report)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("startedAt", report.StartedAt.ToString("O", CultureInfo.InvariantCulture));
            if (report.CompletedAt is { } completed)
            {
                writer.WriteString("completedAt", completed.ToString("O", CultureInfo.InvariantCulture));
            }

            if (report.Failure is { } failure)
            {
                writer.WriteString("failure", failure);
            }

            writer.WriteStartArray("findings");
            foreach (var finding in report.Findings)
            {
                writer.WriteStartObject();
                writer.WriteString("key", finding.Key);
                writer.WriteString("severity", finding.Severity);
                writer.WriteString("summary", finding.Summary);
                writer.WriteString("firstSeen", finding.FirstSeen.ToString("O", CultureInfo.InvariantCulture));
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// Reads a report. A missing or unreadable one is not an error: nothing has run yet, or it is not for this reader.
    /// </summary>
    /// <param name="json">The JSON, or <see langword="null"/> when there is none.</param>
    /// <returns>The report, or <see langword="null"/> when there is no readable one.</returns>
    public static WatchdogReport? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Time(root, "startedAt") is not { } started)
            {
                return null;
            }

            var findings = new List<ReportedFinding>();
            if (root.TryGetProperty("findings", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    if (Text(item, "key") is { Length: > 0 } key && Time(item, "firstSeen") is { } firstSeen)
                    {
                        findings.Add(new ReportedFinding(key, Text(item, "severity") ?? "Warning", Text(item, "summary") ?? string.Empty, firstSeen));
                    }
                }
            }

            return new WatchdogReport(started, Time(root, "completedAt"), Text(root, "failure"), findings);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    static DateTimeOffset? Time(JsonElement element, string name) =>
        Text(element, name) is { } text && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time) ? time : null;
}
