// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Finds what is wrong with a <see cref="Performance"/> before anything is resolved or applied.
/// </summary>
public static partial class SpecValidator
{
    /// <summary>
    /// The problem of a Performance that runs a Cratis Identity and onboarding, and does not say which personas an invitation may grant.
    /// </summary>
    public const string PersonasMissing = "onboarding.personas is required with identity.enabled: name the personas an invitation may grant.";

    [System.Text.RegularExpressions.GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9 _-]*$", System.Text.RegularExpressions.RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex ProviderIdentity { get; }

    /// <summary>
    /// Validates a Performance.
    /// </summary>
    /// <param name="performance">The Performance.</param>
    /// <returns>The problems, empty when the spec is valid.</returns>
    public static IReadOnlyList<string> Validate(Performance performance)
    {
        var spec = performance.Spec;
        var problems = new List<string>();

        ValidateRequiredFields(spec, problems);
        ValidateStorage(spec, problems);
        ValidateProviders(spec, problems);
        ValidateOnboarding(spec, problems);
        ValidateIdentity(spec, problems);
        ValidatePublished(spec, problems);
        ValidateLifetime(spec, problems);
        ValidateIngress(spec, problems);
        AuthProxyValidator.Validate(spec, problems);
        RehearsalsValidator.Validate(spec, problems);
        AnteBrandingValidator.Validate(spec.Onboarding, problems);
        if (!GatewayMode.IsGateway(spec))
        {
            ApplicationPodValidator.Validate(spec.Application, problems);
        }

        return problems;
    }

    static void ValidateRequiredFields(PerformanceSpec spec, List<string> problems)
    {
        if (!GatewayMode.IsGateway(spec) && string.IsNullOrWhiteSpace(spec.Application.Image))
        {
            problems.Add("application.image is required.");
        }

        if (!GatewayMode.NeedsEnvironment(spec))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(spec.Environment.Name))
        {
            problems.Add("environment.name is required.");
        }

        if (string.IsNullOrWhiteSpace(spec.Environment.ConfigMapRef.Name))
        {
            problems.Add("environment.configMapRef.name is required.");
        }
    }

    static void ValidateStorage(PerformanceSpec spec, List<string> problems)
    {
        if (NeedsChronicleReference(spec))
        {
            problems.Add("Name the Chronicle to use with productionRef or chronicle.connectionSecretRef.");
        }

        ValidateSinks(spec, problems);
        ValidateGraph(spec, problems);
    }

    static void ValidateSinks(PerformanceSpec spec, List<string> problems)
    {
        if (spec.Application.Sinks.Any(string.IsNullOrWhiteSpace))
        {
            problems.Add("application.sinks may not hold an empty name.");
        }

        if (spec.Application.Sinks.Count > 0 && spec.Application.Published is not null)
        {
            problems.Add("application.sinks is for a traditional application: a published Stage package declares its sinks in its manifest.");
        }
        else if (spec.Application.Sinks.Count > 0 && spec.ProductionRef is null)
        {
            problems.Add("application.sinks needs productionRef: the Production maps each sink to its storage.");
        }
    }

    static void ValidateGraph(PerformanceSpec spec, List<string> problems)
    {
        if (spec.Application.Graph && spec.Application.Published is not null)
        {
            problems.Add("application.graph is for a traditional application on a Production.");
        }
        else if (spec.Application.Graph && spec.ProductionRef is null)
        {
            problems.Add("application.graph needs productionRef: the graph is the Production's.");
        }
    }

    static bool NeedsChronicleReference(PerformanceSpec spec) =>
        spec.ProductionRef is null && spec.Chronicle is null && spec.Application.Published is null && !GatewayMode.IsGateway(spec);

    static void ValidateIngress(PerformanceSpec spec, List<string> problems)
    {
        if (spec.Ingress.Enabled && spec.Ingress.Hosts.Count == 0)
        {
            problems.Add("ingress.hosts needs at least one host when the ingress is enabled.");
        }

        if (spec.Ingress.Annotations.Keys.Any(string.IsNullOrWhiteSpace))
        {
            problems.Add("ingress.annotations may not hold an empty name.");
        }

        if (spec.Ingress.Enabled && !spec.AuthProxy.Enabled)
        {
            problems.Add("ingress needs authProxy.enabled: AuthProxy is the only public entry point.");
        }
    }

    static void ValidateProviders(PerformanceSpec spec, List<string> problems)
    {
        if (!spec.AuthProxy.Enabled)
        {
            return;
        }

        if (spec.AuthProxy.Providers.Count == 0)
        {
            problems.Add("authProxy.providers needs at least one provider when AuthProxy is enabled.");
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in spec.AuthProxy.Providers)
        {
            if (!ProviderIdentity.IsMatch(provider.Identity))
            {
                problems.Add($"The provider identity '{provider.Identity}' may only hold letters, digits, spaces, hyphens and underscores.");
            }
            else if (!seen.Add(provider.Identity))
            {
                problems.Add($"The provider identity '{provider.Identity}' is used twice.");
            }
        }
    }

    static void ValidateIdentity(PerformanceSpec spec, List<string> problems)
    {
        var identity = spec.Identity;
        if (!identity.Enabled)
        {
            if (spec.AuthProxy.Tenancy?.FromIdentity == true)
            {
                problems.Add("authProxy.tenancy.fromIdentity needs identity.enabled: the tenants come from that service.");
            }

            return;
        }

        if (GatewayMode.IsGateway(spec) || spec.Application.Published is not null)
        {
            problems.Add("identity needs an application the operator runs from an image: a gateway and a published application have no product to answer for.");
        }

        if (!spec.AuthProxy.Enabled)
        {
            problems.Add("identity needs authProxy.enabled: AuthProxy is what asks it for the roles of the person who signed in.");
        }

        if (spec.Application.EventStores.Count == 0)
        {
            problems.Add("identity needs application.eventStores: the decisions about the product are recorded in the first one.");
        }

        if (!Guid.TryParse(identity.Product, out var product) || product == Guid.Empty)
        {
            problems.Add("identity.product must be the id of the product, a Guid, as its operator knows it.");
        }

        if (string.IsNullOrWhiteSpace(identity.Image))
        {
            problems.Add("identity.image is required.");
        }

        var store = identity.EventStore;
        if (!string.IsNullOrWhiteSpace(store) && (spec.Application.EventStores.Contains(store, StringComparer.Ordinal) || string.Equals(store, spec.Onboarding.EventStore, StringComparison.Ordinal)))
        {
            problems.Add("identity.eventStore must differ from the application's event stores and from onboarding.eventStore: the service keeps its own store.");
        }

        if (spec.AuthProxy.RoleAuthorities.Any(authority => string.Equals(authority.Name, IdentityContract.Name, StringComparison.Ordinal)))
        {
            problems.Add($"authProxy.roleAuthorities may not name one '{IdentityContract.Name}' beside identity.enabled: the operator adds that one itself.");
        }
    }

    static void ValidateOnboarding(PerformanceSpec spec, List<string> problems)
    {
        if (!spec.Onboarding.Enabled)
        {
            return;
        }

        if (!spec.AuthProxy.Enabled)
        {
            problems.Add("onboarding needs authProxy.enabled: invitations are exchanged through AuthProxy.");
        }

        if (!spec.Ingress.Enabled || spec.Ingress.Hosts.Count == 0)
        {
            problems.Add("onboarding needs ingress.hosts: Ante and AuthProxy are told the public URL.");
        }

        if (spec.Application.EventStores.Count == 0)
        {
            problems.Add("onboarding needs application.eventStores: the first one is the store Ante observes.");
        }

        var identity = spec.Onboarding.EventStore;
        if (identity is not null && spec.Application.EventStores.Contains(identity, StringComparer.Ordinal))
        {
            problems.Add("onboarding.eventStore must differ from the application's event stores: Ante keeps its own store.");
        }

        if (spec.Identity.Enabled && spec.Onboarding.Personas.All(string.IsNullOrWhiteSpace))
        {
            problems.Add(PersonasMissing);
        }
    }

    static void ValidateLifetime(PerformanceSpec spec, List<string> problems)
    {
        if (spec.Lifetime is not { } lifetime)
        {
            return;
        }

        if (lifetime.Permanent == lifetime.Until.HasValue)
        {
            problems.Add("lifetime needs exactly one of permanent: true and until.");
        }

        if (lifetime.DataRetentionDays < 0)
        {
            problems.Add("lifetime.dataRetentionDays cannot be negative.");
        }
    }

    static void ValidatePublished(PerformanceSpec spec, List<string> problems)
    {
        if (spec.Application.Published is not { } published)
        {
            return;
        }

        ValidatePublishedReferences(published, problems);
        ValidatePublishedHosting(spec, problems);
        ValidateTrustedProxies(published, problems);
        ValidateNotes(published.Notes, problems);
    }

    static void ValidatePublishedReferences(PublishedSpec published, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(published.Version))
        {
            problems.Add("application.published.version is required.");
        }

        if (string.IsNullOrWhiteSpace(published.PackageConfigMapRef.Name))
        {
            problems.Add("application.published.packageConfigMapRef.name is required.");
        }

        if (string.IsNullOrWhiteSpace(published.StorageConnectionSecretRef.Name))
        {
            problems.Add("application.published.storageConnectionSecretRef.name is required.");
        }
    }

    static void ValidatePublishedHosting(PerformanceSpec spec, List<string> problems)
    {
        if (!spec.AuthProxy.Enabled)
        {
            problems.Add("a published application needs authProxy.enabled: it requires a signed-in caller and trusts only AuthProxy.");
        }

        if (!spec.Ingress.Enabled || spec.Ingress.Hosts.Count == 0)
        {
            problems.Add("a published application needs ingress.hosts: Stage only answers the hosts it is published under.");
        }

        if (spec.Onboarding.Enabled)
        {
            problems.Add("onboarding is not supported for a published application.");
        }

        if (spec.Application.Replicas != 1)
        {
            problems.Add("a published application runs one replica: its kernel owns its storage.");
        }
    }

    static void ValidateTrustedProxies(PublishedSpec published, List<string> problems)
    {
        if (published.RolloutTimeoutSeconds <= 0)
        {
            problems.Add("application.published.rolloutTimeoutSeconds must be positive.");
        }

        if (published.TrustedProxies.Count == 0)
        {
            problems.Add("application.published.trustedProxies needs at least one address or network.");
        }

        foreach (var proxy in published.TrustedProxies.Where(proxy => !IsAddressOrNetwork(proxy)))
        {
            problems.Add($"The trusted proxy '{proxy}' is neither an IP address nor a CIDR network.");
        }
    }

    static bool IsAddressOrNetwork(string proxy) =>
        System.Net.IPAddress.TryParse(proxy, out _) || System.Net.IPNetwork.TryParse(proxy, out _);

    static bool IsCollectorUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && IsHttpUrl(url);

    static bool IsHttpUrl(Uri url) => url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;

    static void ValidateNotes(PublishedNotesSpec? notes, List<string> problems)
    {
        if (notes is not { Enabled: true })
        {
            return;
        }

        if (!IsCollectorUrl(notes.CollectorUrl))
        {
            problems.Add("application.published.notes.collectorUrl must be an absolute http or https URL.");
        }

        if (string.IsNullOrWhiteSpace(notes.CollectorTokenSecretRef.Name))
        {
            problems.Add("application.published.notes.collectorTokenSecretRef.name is required.");
        }

        if (string.IsNullOrWhiteSpace(notes.PublicationId))
        {
            problems.Add("application.published.notes.publicationId is required.");
        }

        if (string.IsNullOrWhiteSpace(notes.ApplicationName))
        {
            problems.Add("application.published.notes.applicationName is required.");
        }
    }
}
