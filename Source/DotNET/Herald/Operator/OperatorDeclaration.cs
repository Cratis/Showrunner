// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using Cratis.Showrunner.Herald.Contracts.Operator;
using Cratis.Showrunner.Herald.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Herald.Operator;

/// <summary>
/// Reports the email kinds the product sends to its operator as <see cref="EmailKindsDeclared"/>, once per change.
/// </summary>
/// <remarks>
/// What was last reported is read from the outbox itself, so the answer survives restarts. Several instances of a product
/// start together: the append carries an idempotency key made from the declaration and the one it replaces, so instances that
/// find the same last declaration append the same key and the event store keeps one. The declaration holds no recipient, no
/// value and no credential.
/// </remarks>
/// <param name="options">The <see cref="HeraldOptions"/>.</param>
/// <param name="overrides">What the operator decided, which shows in the declaration.</param>
/// <param name="logger">The logger.</param>
[Singleton]
public class OperatorDeclaration(IOptions<HeraldOptions> options, OperatorOverrides overrides, ILogger<OperatorDeclaration> logger)
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Builds the declaration from the templates folder and the configuration.
    /// </summary>
    /// <returns>The declaration.</returns>
    public EmailKindsDeclared Build()
    {
        var settings = options.Value;
        var folder = settings.TemplatesFolder;
        List<DeclaredEmailKind> kinds = [];
        foreach (var manifestPath in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            var kind = Path.GetFileNameWithoutExtension(manifestPath);
            var manifest = EmailManifest.Parse(kind, File.ReadAllText(manifestPath));
            List<DeclaredEmailLanguage> languages = [];
            foreach (var templatePath in Directory.GetFiles(folder, $"{kind}.*.html").Order(StringComparer.Ordinal))
            {
                var language = Path.GetFileNameWithoutExtension(templatePath)[(kind.Length + 1)..];
                var header = File.ReadAllText(templatePath).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Take(6).ToArray();
                languages.Add(new(language, header.Any(line => line.StartsWith("subject:", StringComparison.Ordinal)), header.Any(line => line.StartsWith("preview:", StringComparison.Ordinal))));
            }

            foreach (var defined in overrides.Decisions.Templates.Where(pair => pair.Key.Kind == kind && languages.TrueForAll(l => l.Language != pair.Key.Language)))
            {
                languages.Add(new(defined.Key.Language, true, defined.Value.Preview.Length > 0));
            }

            kinds.Add(new(
                kind,
                [.. languages.OrderBy(l => l.Language, StringComparer.Ordinal)],
                [.. manifest.Values.Select(value => new DeclaredEmailValue(value.Name, value.Required))],
                settings.Operator.RequestableKinds.Contains(kind, StringComparer.Ordinal)));
        }

        var look = overrides.Look ?? settings.Look;
        var sender = overrides.Sender ?? settings.Sender;
        return new(settings.Operator.Environment, kinds, look.BrandColor, look.Footer, sender.Name);
    }

    /// <summary>
    /// Reports the kinds to the outbox of an event store unless it already reports exactly this.
    /// </summary>
    /// <param name="eventStore">The event store, in the namespace the operator reads the product's outbox from.</param>
    /// <returns>Whether anything was reported.</returns>
    /// <exception cref="InvalidOperationException">The event store refused the declaration.</exception>
    public async Task<bool> Report(IEventStore eventStore)
    {
        var operatorOptions = options.Value.Operator;
        var declaration = Build();
        var outbox = eventStore.GetEventSequence(EventSequenceId.Outbox);
        var declared = eventStore.EventTypes.GetEventTypeFor(typeof(EmailKindsDeclared));
        var reported = await outbox.GetForEventSourceIdAndEventTypes(operatorOptions.Product, [declared]);
        var last = reported
            .Select(appended => (Event: appended.Content as EmailKindsDeclared, appended.Context.SequenceNumber))
            .LastOrDefault(pair => pair.Event?.Environment == operatorOptions.Environment);

        if (last.Event is not null && Serialize(last.Event) == Serialize(declaration))
        {
            return false;
        }

        var key = new IdempotencyKey($"herald-kinds-{Fingerprint(declaration)}-{(last.Event is null ? "first" : last.SequenceNumber.Value.ToString())}");
        using var audience = EventTags.Audience(operatorOptions.OperatorAudience!);
        var result = await outbox.AppendOnce(operatorOptions.Product, declaration, key);
        if (result.HasIdempotencyConflicts || result.WasAlreadyAppended)
        {
            return false;
        }

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"The event store refused the declaration of the email kinds of '{operatorOptions.Product}'.");
        }

        logger.Declared(declaration.Kinds.Count);
        return true;
    }

    static string Serialize(EmailKindsDeclared declaration) => JsonSerializer.Serialize(declaration, _json);

    static string Fingerprint(EmailKindsDeclared declaration) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Serialize(declaration))))[..32];
}
