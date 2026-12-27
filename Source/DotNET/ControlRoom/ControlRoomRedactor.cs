// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// Masks what must not leave an environment, before an answer does: connection strings with credentials, bearer tokens, keys, values that are named
/// like secrets, and the fields Chronicle marks as personal data. Whatever an agent reads enters a model's context and a transcript, so this runs in the
/// environment, on every answer that carries text or documents.
/// </summary>
public static partial class ControlRoomRedactor
{
    /// <summary>
    /// What replaces a masked value.
    /// </summary>
    public const string Mask = "[REDACTED]";

    /// <summary>
    /// Masks secrets in text, such as a log.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with its secrets masked, and how many values were masked.</returns>
    public static ControlRoomRedaction Redact(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new(text ?? string.Empty, 0);
        }

        var count = 0;
        var result = text;
        foreach (var (pattern, replacement) in Patterns)
        {
            result = pattern.Replace(result, match =>
            {
                count++;
                return match.Result(replacement);
            });
        }

        return new(result, count);
    }

    /// <summary>
    /// Masks secrets in every string of a JSON document, and masks the value of every field whose name is one of the personal data fields.
    /// </summary>
    /// <param name="json">The JSON.</param>
    /// <param name="personalFields">The names of the fields Chronicle marks as personal data, compared without regard to case. Null or empty masks none.</param>
    /// <returns>The JSON, redacted, and how many values were masked. Text that is not JSON is redacted as text.</returns>
    public static ControlRoomRedaction RedactJson(string json, IReadOnlyCollection<string>? personalFields)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return Redact(json);
        }

        if (node is null)
        {
            return new(json, 0);
        }

        var fields = new HashSet<string>(personalFields ?? [], StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var redacted = Walk(node, fields, ref count);
        return new(redacted?.ToJsonString() ?? "null", count);
    }

    static JsonNode? Walk(JsonNode? node, HashSet<string> personal, ref int count)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(_ => _.Key).ToList())
                {
                    var value = obj[key];
                    if (value is not null && (personal.Contains(key) || SecretName().IsMatch(key)) && value is not JsonObject and not JsonArray)
                    {
                        obj[key] = Mask;
                        count++;
                    }
                    else
                    {
                        var walked = Walk(value, personal, ref count);
                        if (!ReferenceEquals(walked, value))
                        {
                            obj[key] = walked;
                        }
                    }
                }

                return obj;

            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    var item = array[i];
                    var walked = Walk(item, personal, ref count);
                    if (!ReferenceEquals(walked, item))
                    {
                        array[i] = walked;
                    }
                }

                return array;

            case JsonValue value when value.TryGetValue<string>(out var text):
                var redaction = Redact(text);
                count += redaction.Count;
                return redaction.Count == 0 ? value : JsonValue.Create(redaction.Text);

            default:
                return node;
        }
    }

    static readonly (Regex Pattern, string Replacement)[] Patterns =
    [
        (PrivateKey(), Mask),
        (ConnectionString(), "$1" + Mask + "$3"),
        (Bearer(), "$1" + Mask),
        (JsonWebToken(), Mask),
        (NamedSecret(), "$1" + Mask),
        (CloudKey(), Mask)
    ];

    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?-----END [A-Z ]*PRIVATE KEY-----", RegexOptions.None, 1000)]
    private static partial Regex PrivateKey();

    // scheme://user:password@host — masks the password, keeps the rest readable.
    [GeneratedRegex(@"([a-zA-Z][a-zA-Z0-9+.\-]*://[^\s:/@]+:)([^\s@/]+)(@)", RegexOptions.None, 1000)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"(?i)(\bBearer\s+)[A-Za-z0-9\-._~+/]+=*", RegexOptions.None, 1000)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]*", RegexOptions.None, 1000)]
    private static partial Regex JsonWebToken();

    // password=..., "token": "...", api-key: ..., client_secret=...
    [GeneratedRegex(@"(?i)(\b[A-Za-z0-9_.\-]*(?:password|passwd|pwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key)[A-Za-z0-9_.\-]*[""']?\s*[=:]\s*[""']?)([^\s""',;&]+)", RegexOptions.None, 1000)]
    private static partial Regex NamedSecret();

    [GeneratedRegex(@"\b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\bgh[pousr]_[A-Za-z0-9]{30,}\b", RegexOptions.None, 1000)]
    private static partial Regex CloudKey();

    [GeneratedRegex(@"(?i)password|passwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key|connection[_\-]?string", RegexOptions.None, 1000)]
    private static partial Regex SecretName();
}
