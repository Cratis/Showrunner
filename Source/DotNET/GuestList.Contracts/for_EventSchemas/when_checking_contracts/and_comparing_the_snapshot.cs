// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Compliance.GDPR;
using Cratis.Chronicle.Schemas;
using Cratis.Serialization;
using Cratis.Showrunner.GuestList.Contracts.Audiences;
using Cratis.Types;

namespace Cratis.Showrunner.GuestList.Contracts.for_EventSchemas.when_checking_contracts;

/// <summary>
/// Guards released contract generations while keeping the snapshot current for unreleased ones. A released generation may
/// only change in a way Chronicle evolves in place: an optional or nullable property added, or a tolerated change such as an
/// enumeration gaining a member. Anything else needs a new generation and a migration.
/// </summary>
public class and_comparing_the_snapshot : Specification
{
    const string ProjectFolder = "GuestList.Contracts";
    const string ProjectFile = "GuestList.Contracts.csproj";
    const string SnapshotName = "EventSchemas.snapshot.json";
    const string ReleasedName = "ReleasedEventSchemas.json";
    const string UpdateVariable = "GUESTLIST_UPDATE_EVENT_SCHEMA_SNAPSHOT";
    static readonly JsonSerializerOptions _snapshotOptions = new() { WriteIndented = true };

    [Fact]
    void should_preserve_every_existing_generation()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ProjectFolder, ProjectFile)))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        directory = new DirectoryInfo(Path.Combine(directory.FullName, ProjectFolder));
        var path = Path.Combine(directory.FullName, SnapshotName);
        Assert.True(File.Exists(path), $"Missing canonical event schema snapshot: {path}");
        var pii = new PIIMetadataProvider();
        var generator = new JsonSchemaGenerator(
            new ComplianceMetadataResolver(
                new KnownInstancesOf<ICanProvideComplianceMetadataForType>(pii),
                new KnownInstancesOf<ICanProvideComplianceMetadataForProperty>(pii)),
            new CamelCaseNamingPolicy(),
            Substitute.For<IDerivedTypes>());

        var schemas = typeof(AudienceGranted).Assembly.GetTypes()
            .Where(type => Attribute.IsDefined(type, typeof(EventTypeAttribute)) ||
                           type.GetCustomAttributes(false).Any(attribute =>
                               attribute.GetType().IsGenericType &&
                               attribute.GetType().GetGenericTypeDefinition() == typeof(EventTypeGenerationForAttribute<>)))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToDictionary(
                type => $"{type.GetEventType().Id.Value}:{type.GetEventType().Generation.Value}",
                type => SchemaFor(type, generator),
                StringComparer.Ordinal);

        Assert.NotEmpty(schemas);
        var existing = File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, JsonNode>>(File.ReadAllText(path))!
            : new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        var releasedPath = Path.Combine(directory.FullName, ReleasedName);
        Assert.True(File.Exists(releasedPath), $"Missing released-generation marker: {releasedPath}");
        var released = JsonSerializer.Deserialize<string[]>(File.ReadAllText(releasedPath))!;
        Assert.Equal(released.Length, released.Distinct(StringComparer.Ordinal).Count());
        var missingReleased = released.Where(key => !existing.ContainsKey(key) || !schemas.ContainsKey(key)).ToArray();
        Assert.True(missingReleased.Length == 0,
            $"Released event generations must remain in both the snapshot and code: {string.Join(", ", missingReleased)}.");
        var brokenReleased = released.Where(key => existing.ContainsKey(key) && schemas.ContainsKey(key) &&
            !EvolvesInPlace(existing[key], schemas[key])).ToArray();
        Assert.True(brokenReleased.Length == 0,
            $"Released event schemas changed in a way Chronicle cannot evolve in place: {string.Join(", ", brokenReleased)}. Only add optional or nullable properties or enumeration members to a released generation; otherwise bump the generation and add a migration.");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, JsonSerializer.Serialize(schemas, _snapshotOptions) + "\n");
            return;
        }

        var outOfDate = existing.Keys.Union(schemas.Keys).Where(key =>
            !existing.TryGetValue(key, out var previous) || !schemas.TryGetValue(key, out var current) ||
            !JsonNode.DeepEquals(previous, current)).ToArray();
        Assert.True(outOfDate.Length == 0,
            $"Event schema snapshot needs updating for: {string.Join(", ", outOfDate)}. Run {UpdateVariable}=1 dotnet test Source/DotNET/GuestList.Contracts/GuestList.Contracts.csproj --filter FullyQualifiedName~and_comparing_the_snapshot, then commit the snapshot.");
    }

    static bool EvolvesInPlace(JsonNode released, JsonNode current) =>
        SchemaEvolution.Classify(JsonSchema.FromJson(released.ToJsonString()), JsonSchema.FromJson(current.ToJsonString())) is
            SchemaEvolutionKind.Identical or SchemaEvolutionKind.Tolerated or SchemaEvolutionKind.Additive;

    static JsonNode SchemaFor(Type type, JsonSchemaGenerator generator)
    {
        var schema = JsonNode.Parse(generator.Generate(type).ToJson())!;
        var previousGeneration = type.GetCustomAttributes(false).FirstOrDefault(attribute =>
            attribute.GetType().IsGenericType &&
            attribute.GetType().GetGenericTypeDefinition() == typeof(EventTypeGenerationForAttribute<>));
        if (previousGeneration is not null)
        {
            // Chronicle ignores CLR titles when comparing stored schemas. Retain the original
            // event type's title when its prior generation is represented by a V1 record.
            schema["title"] = previousGeneration.GetType().GetGenericArguments()[0].Name;
        }

        return schema;
    }
}
#endif
