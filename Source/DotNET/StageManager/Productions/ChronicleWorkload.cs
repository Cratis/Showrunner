// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.StageManager.Performances;

namespace Cratis.Showrunner.StageManager.Productions;

/// <summary>
/// Creates the StatefulSet that runs Chronicle and its headless Service. The Service's port is named <c>chronicle</c>,
/// so DNS answers <c>_chronicle._tcp</c> SRV queries and applications find every ready node through <c>chronicle+srv://</c>.
/// </summary>
public static class ChronicleWorkload
{
    /// <summary>
    /// The image Chronicle runs from: the production image, which requires a TLS certificate.
    /// </summary>
    public const string Image = "cratis/chronicle";

    /// <summary>
    /// The port applications, the Workbench and the health checks use.
    /// </summary>
    public const int Port = 35000;

    /// <summary>
    /// The port the nodes of a cluster talk to each other on.
    /// </summary>
    public const int SiloPort = 11111;

    /// <summary>
    /// The port of the Orleans client gateway.
    /// </summary>
    public const int GatewayPort = 30000;

    /// <summary>
    /// The group the mounted Secret files are readable by. The files are mode 0440, so without a group the kernel, which runs as a user of its own, cannot read them.
    /// </summary>
    public const long FileGroup = 10001;

    /// <summary>
    /// Where the TLS certificate is mounted.
    /// </summary>
    public const string CertificateDirectory = "/run/secrets/chronicle-tls";

    /// <summary>
    /// Where the password of the federation listener's certificate is mounted.
    /// </summary>
    public const string FederationDirectory = "/run/secrets/chronicle-federation";

    /// <summary>
    /// Where the key-encryption key of the federation identity is mounted.
    /// </summary>
    public const string FederationKeyDirectory = "/run/secrets/chronicle-federation-key";

    /// <summary>
    /// The key of the Secret that holds the key-encryption key, and the name of the file it is mounted as.
    /// </summary>
    public const string FederationKeyKey = "key";

    const string Component = "chronicle";
    const string EncryptionDirectory = "/run/secrets/chronicle-encryption";
    const string EncryptionVolume = "chronicle-encryption";
    const string FederationVolume = "chronicle-federation";
    const string FederationKeyVolume = "chronicle-federation-key";
    const string Prefix = "Cratis__Chronicle__";
    const string CertificateVolume = "chronicle-tls";

    /// <summary>
    /// Creates the headless Service of Chronicle.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <returns>The Service.</returns>
    public static V1Service Service(Production production)
    {
        var names = ProductionNames.For(production);
        var ports = new List<V1ServicePort>
        {
            new() { Name = "chronicle", Protocol = "TCP", Port = Port, TargetPort = "chronicle" },
            new() { Name = "silo", Protocol = "TCP", Port = SiloPort, TargetPort = "silo" },
            new() { Name = "gateway", Protocol = "TCP", Port = GatewayPort, TargetPort = "gateway" }
        };
        if (production.Spec.Federation.Enabled)
        {
            ports.Add(new() { Name = "federation", Protocol = "TCP", Port = production.Spec.Federation.Port, TargetPort = "federation" });
        }

        return new()
        {
            ApiVersion = "v1",
            Kind = "Service",
            Metadata = ProductionMetadata.Create(production, names.Chronicle, Component),
            Spec = new()
            {
                ClusterIP = "None",
                Selector = ProductionMetadata.Labels(production, Component),
                Ports = ports
            }
        };
    }

    /// <summary>
    /// Gets the clustering type of Chronicle: one node keeps the single-writer lease, more form one Orleans cluster through the database.
    /// </summary>
    /// <param name="spec">The spec of the Production.</param>
    /// <returns><c>MongoDB</c> or <c>Sql</c> above one replica, or null for one replica.</returns>
    public static string? ClusteringOf(ProductionSpec spec) => spec.Replicas switch
    {
        <= 1 => null,
        _ when StorageKinds.IsSql(spec.Database.Kind) => "Sql",
        _ => "MongoDB"
    };

    /// <summary>
    /// Creates the StatefulSet of Chronicle.
    /// </summary>
    /// <param name="production">The Production.</param>
    /// <param name="kernel">The kernel configuration of the Production.</param>
    /// <param name="previousEncryptionCertificates">The number of previous encryption certificates, or null to use the legacy TLS keystore for encryption.</param>
    /// <returns>The StatefulSet.</returns>
    public static V1StatefulSet StatefulSet(Production production, ChronicleKernelConfiguration kernel, int? previousEncryptionCertificates)
    {
        var names = ProductionNames.For(production);
        var spec = production.Spec;
        var labels = ProductionMetadata.Labels(production, Component);

        var environment = BaseEnvironment(kernel, names, previousEncryptionCertificates is null);
        environment.Add(FromSecret($"{Prefix}Authentication__AdminUser__Password", names.Credentials, ChronicleCredentials.AdminPasswordKey));
        environment.Add(FromSecret($"{Prefix}Clients__0__ClientId", names.Credentials, ChronicleCredentials.ClientIdKey));
        environment.Add(FromSecret($"{Prefix}Clients__0__ClientSecret", names.Credentials, ChronicleCredentials.ClientSecretKey));

        // Stage Manager connects as a client of its own, so the applications' secret is not what the operator holds, and it is never listed for enrollment.
        environment.Add(FromSecret($"{Prefix}Clients__1__ClientId", names.OperatorClient, ChronicleCredentials.ClientIdKey));
        environment.Add(FromSecret($"{Prefix}Clients__1__ClientSecret", names.OperatorClient, ChronicleCredentials.ClientSecretKey));

        // Applications connect as Clients__0, and their connection page redeems the enrollment code of Cratis Direct through that client. The kernel
        // refuses that to anyone but an administrator or a client listed here, and the listing grants the one capability and nothing else. It is listed
        // for every production, because that page is how a production that has no federation yet becomes federated.
        environment.Add(FromSecret($"{Prefix}Federation__Enrollment__Applications__0", names.Credentials, ChronicleCredentials.ClientIdKey));

        if (ManagedVault.ChronicleToken(spec, names) is { } token)
        {
            environment.Add(FromSecret("VAULT_TOKEN", token.Secret, token.Key));
        }

        if (ClusteringOf(spec) is { } clustering)
        {
            environment.Add(new() { Name = $"{Prefix}Clustering__Type", Value = clustering });
            environment.Add(new() { Name = $"{Prefix}Clustering__ClusterId", Value = names.Production });
            environment.Add(new() { Name = $"{Prefix}Clustering__ServiceId", Value = names.Production });
            environment.Add(new() { Name = $"{Prefix}Clustering__AdvertisedIP", ValueFrom = new() { FieldRef = new() { FieldPath = "status.podIP" } } });
        }

        var volumes = new List<V1Volume>
        {
            new()
            {
                Name = CertificateVolume,
                Secret = new() { SecretName = names.ChronicleTls, DefaultMode = 0x120, Items = [new() { Key = ProductionCertificates.KeystoreKey, Path = ProductionCertificates.KeystoreKey }] }
            }
        };
        var mounts = new List<V1VolumeMount> { new() { Name = CertificateVolume, MountPath = CertificateDirectory, ReadOnlyProperty = true } };
        if (previousEncryptionCertificates is { } previousCount)
        {
            volumes.Add(EncryptionCertificates(names, previousCount, environment));
            mounts.Add(new() { Name = EncryptionVolume, MountPath = EncryptionDirectory, ReadOnlyProperty = true });
        }

        var containerPorts = new List<V1ContainerPort>
        {
            new() { Name = "chronicle", ContainerPort = Port },
            new() { Name = "silo", ContainerPort = SiloPort },
            new() { Name = "gateway", ContainerPort = GatewayPort }
        };
        if (spec.Federation.Enabled)
        {
            containerPorts.Add(new() { Name = "federation", ContainerPort = spec.Federation.Port });
            volumes.Add(new()
            {
                Name = FederationVolume,
                Secret = new() { SecretName = names.KeystorePassword, DefaultMode = 0x120, Items = [new() { Key = ProductionCertificates.KeystorePasswordKey, Path = ProductionCertificates.KeystorePasswordKey }] }
            });
            mounts.Add(new() { Name = FederationVolume, MountPath = FederationDirectory, ReadOnlyProperty = true });
        }

        // The key the kernel wraps a federation identity's private key with, for every production: the application's connection page can enroll
        // one that has no federation configured.
        volumes.Add(new()
        {
            Name = FederationKeyVolume,
            Secret = new() { SecretName = names.FederationKey, DefaultMode = 0x120, Items = [new() { Key = FederationKeyKey, Path = FederationKeyKey }] }
        });
        mounts.Add(new() { Name = FederationKeyVolume, MountPath = FederationKeyDirectory, ReadOnlyProperty = true });
        environment.Add(new() { Name = $"{Prefix}Federation__Hosted__KeyEncryptionKeyPath", Value = $"{FederationKeyDirectory}/{FederationKeyKey}" });

        if (kernel.Connections.Sources.Count > 0)
        {
            volumes.Add(new() { Name = kernel.Connections.VolumeName, Projected = new() { DefaultMode = 0x120, Sources = [.. kernel.Connections.Sources.Select(ProjectedSource)] } });
            mounts.Add(new() { Name = kernel.Connections.VolumeName, MountPath = kernel.Connections.MountPath, ReadOnlyProperty = true });
        }

        return new()
        {
            ApiVersion = "apps/v1",
            Kind = "StatefulSet",
            Metadata = ProductionMetadata.Create(production, names.Chronicle, Component),
            Spec = new()
            {
                Replicas = spec.Replicas,
                ServiceName = names.Chronicle,
                PodManagementPolicy = "Parallel",
                UpdateStrategy = new() { Type = "RollingUpdate" },
                Selector = new() { MatchLabels = labels },
                Template = new()
                {
                    Metadata = new() { Labels = labels },
                    Spec = new()
                    {
                        AutomountServiceAccountToken = false,
                        NodeSelector = spec.Scheduling.NodeSelectorFor(),
                        Tolerations = spec.Scheduling.TolerationsForPod(),
                        SecurityContext = new() { FsGroup = FileGroup, SeccompProfile = new() { Type = "RuntimeDefault" } },
                        Volumes = volumes,
                        Containers =
                        [
                            new()
                            {
                                Name = Component,
                                Image = $"{Image}:{spec.Version}",
                                Ports = containerPorts,
                                Env = environment,
                                Resources = spec.Resources.ToRequirements(),
                                VolumeMounts = mounts,
                                StartupProbe = new() { TcpSocket = new() { Port = "chronicle" }, PeriodSeconds = 5, FailureThreshold = 60 },
                                LivenessProbe = new() { HttpGet = new() { Path = "/health/live", Port = "chronicle", Scheme = "HTTPS" }, PeriodSeconds = 10 },
                                ReadinessProbe = new() { HttpGet = new() { Path = "/health/ready", Port = "chronicle", Scheme = "HTTPS" }, PeriodSeconds = 5 },
                                SecurityContext = new() { AllowPrivilegeEscalation = false, Capabilities = new() { Drop = ["ALL"] } }
                            }
                        ]
                    }
                }
            }
        };
    }

    /// <summary>
    /// Reads Chronicle's version tag from an existing StatefulSet, even when the image includes a registry or digest.
    /// </summary>
    /// <param name="statefulSet">The StatefulSet to read, if it exists.</param>
    /// <returns>The exact tag, or null when the image does not identify a Chronicle version.</returns>
    internal static string? VersionOf(V1StatefulSet? statefulSet)
    {
        var image = statefulSet?.Spec?.Template?.Spec?.Containers
            ?.FirstOrDefault(container => string.Equals(container.Name, Component, StringComparison.Ordinal))?.Image;
        if (string.IsNullOrEmpty(image))
        {
            return null;
        }

        var digest = image.IndexOf('@');
        var reference = digest < 0 ? image : image[..digest];
        var separator = reference.LastIndexOf(':');
        if (separator <= reference.LastIndexOf('/') || separator == reference.Length - 1)
        {
            return null;
        }

        var repository = reference[..separator];
        return string.Equals(repository, Image, StringComparison.Ordinal) || repository.EndsWith($"/{Image}", StringComparison.Ordinal)
            ? reference[(separator + 1)..]
            : null;
    }

    static List<V1EnvVar> BaseEnvironment(ChronicleKernelConfiguration kernel, ProductionNames names, bool legacyEncryption)
    {
        var variables = kernel.EnvironmentVariables
            .Append(new($"{Prefix}Tls__CertificatePath", $"{CertificateDirectory}/{ProductionCertificates.KeystoreKey}"))
            .Append(new($"{Prefix}Authentication__AdminUser__Username", ChronicleCredentials.AdminUserName));
        if (legacyEncryption)
        {
            // Older versions cannot keep a previous certificate. Leave their TLS keystore settings as they were.
            variables = variables.Append(new($"{Prefix}EncryptionCertificate__CertificatePath", $"{CertificateDirectory}/{ProductionCertificates.KeystoreKey}"));
        }

        var environment = variables.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new V1EnvVar { Name = pair.Key, Value = pair.Value })
            .ToList();

        // Values that are secret come from their Secrets and never stand in the StatefulSet.
        environment.Add(FromSecret($"{Prefix}Tls__CertificatePassword", names.KeystorePassword, ProductionCertificates.KeystorePasswordKey));
        if (legacyEncryption)
        {
            environment.Add(FromSecret($"{Prefix}EncryptionCertificate__CertificatePassword", names.KeystorePassword, ProductionCertificates.KeystorePasswordKey));
        }

        return environment;
    }

    static V1Volume EncryptionCertificates(ProductionNames names, int previousCount, List<V1EnvVar> environment)
    {
        const string active = ChronicleEncryptionCertificate.ActiveCertificate;
        var files = new List<V1KeyToPath> { new() { Key = active, Path = active } };
        AddEncryptionSettings(environment, names.ChronicleEncryption, string.Empty, (active, ChronicleEncryptionCertificate.ActivePassword));
        for (var index = 0; index < previousCount; index++)
        {
            var file = ChronicleEncryptionCertificate.PreviousCertificate(index);
            files.Add(new() { Key = file, Path = file });
            AddEncryptionSettings(environment, names.ChronicleEncryption, $"Previous__{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}__", (file, ChronicleEncryptionCertificate.PreviousPassword(index)));
        }

        return new() { Name = EncryptionVolume, Secret = new() { SecretName = names.ChronicleEncryption, DefaultMode = 0x120, Items = files } };
    }

    static void AddEncryptionSettings(List<V1EnvVar> environment, string secret, string entry, (string Certificate, string Password) file)
    {
        var setting = $"{Prefix}EncryptionCertificate__{entry}";
        environment.Add(new() { Name = $"{setting}CertificatePath", Value = $"{EncryptionDirectory}/{file.Certificate}" });
        environment.Add(FromSecret($"{setting}CertificatePassword", secret, file.Password));
    }

    static V1EnvVar FromSecret(string name, string secret, string key) =>
        new() { Name = name, ValueFrom = new() { SecretKeyRef = new() { Name = secret, Key = key } } };

    static V1VolumeProjection ProjectedSource(SecretSource source) => new()
    {
        Secret = new()
        {
            Name = source.SecretName,
            Items = source.Items?.Select(item => new V1KeyToPath { Key = item.Key, Path = item.Value }).ToList()
        }
    };
}
