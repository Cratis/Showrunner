// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.Json;
using Cratis.Showrunner.StageManager.Productions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using DotNet.Testcontainers.Volumes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Showrunner.StageManager.Integration.given;

/// <summary>
/// Runs the unmodified bootstrap script of a managed Vault next to real Vault nodes, with a stub <c>kubectl</c> that keeps Secrets in a volume.
/// </summary>
internal sealed class ManagedVaultBootstrap : IAsyncDisposable
{
    /// <summary>
    /// The number of reads of the Chronicle Secret after which the helper has made several passes of its loop.
    /// </summary>
    internal const int SeveralPasses = 5;

    const string Namespace = "specs";

    /// <summary>
    /// The stub <c>kubectl</c>. It supports only the calls the bootstrap script makes. The call log holds verbs and names, never values.
    /// </summary>
#pragma warning disable MA0136 // Script() normalizes the line endings before the stub is written.
    const string Kubectl =
        """
        #!/usr/bin/env bash
        set -uo pipefail
        store="${STUB_STORE:-/secrets}"
        fail() { echo "stub kubectl: $1" >&2; exit 1; }

        [ "${2:-}" = "secret" ] || fail "unsupported call"
        case "$1" in
        get)
            name="$3"
            [ "${4:-}" = "-n" ] || fail "unsupported call"
            shift 5
            echo "get ${name}" >> "${store}/.calls"
            [ -e "${store}/.get-fails" ] && fail "get failed"
            case "$*" in
                "") [ -d "${store}/${name}" ] || fail "not found" ;;
                "--ignore-not-found -o name") if [ -d "${store}/${name}" ]; then echo "secret/${name}"; fi ;;
                "-o jsonpath={.data."*"}")
                    [ -d "${store}/${name}" ] || fail "not found"
                    key="${2#jsonpath=\{.data.}"
                    key="${key%\}}"
                    if [ -f "${store}/${name}/${key}" ]; then base64 < "${store}/${name}/${key}" | tr -d '\n'; fi ;;
                *) fail "unsupported call" ;;
            esac
            ;;
        create)
            [ "${3:-}" = "generic" ] || fail "unsupported call"
            name="$4"
            shift 4
            dry=false
            literals=()
            while [ $# -gt 0 ]; do
                case "$1" in
                    -n) shift 2 ;;
                    --from-literal=*) literals+=("${1#--from-literal=}"); shift ;;
                    --dry-run=server) dry=true; shift ;;
                    *) fail "unsupported call" ;;
                esac
            done
            [ -d "${store}/${name}" ] && fail "already exists"
            [ "${dry}" = "true" ] && exit 0
            echo "create ${name}" >> "${store}/.calls"
            left=$(cat "${store}/.create-fails" 2>/dev/null || echo 0)
            if [ "${left}" -gt 0 ]; then
                echo $((left - 1)) > "${store}/.create-fails"
                fail "create failed"
            fi
            new=$(mktemp -d "${store}/.new.XXXXXX") || fail "create failed"
            for literal in "${literals[@]}"; do printf '%s' "${literal#*=}" > "${new}/${literal%%=*}"; done
            mv "${new}" "${store}/${name}" || fail "create failed"
            [ -e "${store}/.create-lies" ] && fail "create failed"
            exit 0
            ;;
        *) fail "unsupported call" ;;
        esac
        """;
#pragma warning restore MA0136

    readonly Production _production;
    readonly ProductionNames _names;
    readonly INetwork _network = ManagedVaultRestart.IsolatedNetwork();
    readonly IVolume _secrets = new VolumeBuilder().WithLogger(NullLogger.Instance).Build();
    readonly List<Node> _nodes = [];
    IContainer? _toolbox;

    internal ManagedVaultBootstrap(string tier)
    {
        _production = new()
        {
            Metadata = new() { Name = "bootstrap-spec", NamespaceProperty = Namespace },
            Spec = new() { Vault = new() { Mode = ProductionModes.Managed, Managed = new() { Tier = tier } } }
        };
        _names = ProductionNames.For(_production);
    }

    internal string KeysSecret => _names.VaultKeys;

    internal string ChronicleSecret => _names.VaultChronicleToken;

    public async ValueTask DisposeAsync()
    {
        foreach (var node in _nodes)
        {
            await node.DisposeAsync();
        }

        if (_toolbox is not null)
        {
            await _toolbox.DisposeAsync();
        }

        await _secrets.DisposeAsync();
        await _network.DisposeAsync();
    }

    internal async Task Prepare(CancellationToken cancellationToken)
    {
        _toolbox = new ContainerBuilder(ManagedVault.BootstrapImage)
            .WithLogger(NullLogger.Instance)
            .WithNetwork(_network)
            .WithVolumeMount(_secrets, "/secrets")
            .WithCreateParameterModifier(parameters => parameters.HostConfig.Init = true)
            .WithEntrypoint("/bin/bash", "-c")
            .WithCommand("while true; do sleep 60; done")
            .Build();
        await _toolbox.StartAsync(cancellationToken);
    }

    internal Node AddNode()
    {
        var node = new Node(this, _nodes.Count);
        _nodes.Add(node);
        return node;
    }

    internal Task CreateSecret(string name, string key, string value, CancellationToken cancellationToken) =>
        Run("mkdir -p \"/secrets/$1\" && printf '%s' \"$3\" > \"/secrets/$1/$2\"", cancellationToken, name, key, value);

    internal async Task<string?> SecretValue(string name, string key, CancellationToken cancellationToken)
    {
        var result = await Exec("cat \"/secrets/$1/$2\" 2>/dev/null", cancellationToken, name, key);
        return result.ExitCode == 0L ? result.Stdout : null;
    }

    internal async Task<bool> SecretExists(string name, CancellationToken cancellationToken) =>
        (await Exec("[ -d \"/secrets/$1\" ]", cancellationToken, name)).ExitCode == 0L;

    internal Task SetFault(string fault, string content, CancellationToken cancellationToken) =>
        Run("printf '%s' \"$2\" > \"/secrets/.$1\"", cancellationToken, fault, content);

    internal Task ClearFault(string fault, CancellationToken cancellationToken) =>
        Run("rm -f \"/secrets/.$1\"", cancellationToken, fault);

    internal Task ForgetCalls(CancellationToken cancellationToken) => Run("rm -f /secrets/.calls", cancellationToken);

    internal Task<bool> WaitForSecret(string name, CancellationToken cancellationToken) =>
        WaitFor(() => SecretExists(name, cancellationToken), cancellationToken);

    internal Task<bool> WaitForPasses(CancellationToken cancellationToken) => WaitFor(
        async () =>
        {
            var result = await Exec("grep -c \"^get $1\\$\" /secrets/.calls", cancellationToken, ChronicleSecret);
            return int.TryParse(result.Stdout.Trim(), CultureInfo.InvariantCulture, out var reads) && reads >= SeveralPasses;
        },
        cancellationToken);

    internal async Task<SealState?> SealStatus(Node node, CancellationToken cancellationToken)
    {
        var result = await Exec("curl -fsS --max-time 5 \"$1/v1/sys/seal-status\"", cancellationToken, node.Address);
        if (result.ExitCode != 0L)
        {
            return null;
        }

        using var document = JsonDocument.Parse(result.Stdout);
        var seal = document.RootElement;
        return new(
            seal.GetProperty("initialized").GetBoolean(),
            seal.GetProperty("sealed").GetBoolean(),
            seal.TryGetProperty("cluster_id", out var cluster) ? cluster.GetString() : null);
    }

    internal Task<bool> WaitForUnsealed(Node node, CancellationToken cancellationToken) => WaitFor(
        async () => await SealStatus(node, cancellationToken) is { Initialized: true, Sealed: false },
        cancellationToken);

    /// <summary>
    /// Gets the nodes that vote in the Raft cluster. A node that has just joined does not vote until Vault finds it stable, and does not count toward a quorum before that.
    /// </summary>
    /// <param name="node">The node to ask.</param>
    /// <param name="cancellationToken">The token to cancel with.</param>
    /// <returns>The identifiers of the voting nodes, in order.</returns>
    internal async Task<string[]> RaftVoters(Node node, CancellationToken cancellationToken)
    {
        var answer = await AsRoot(node, "GET", "sys/storage/raft/configuration", string.Empty, cancellationToken);
        if (answer is null)
        {
            return [];
        }

        using var document = JsonDocument.Parse(answer);
        return [.. document.RootElement.GetProperty("data").GetProperty("config").GetProperty("servers").EnumerateArray()
            .Where(server => server.GetProperty("voter").GetBoolean())
            .Select(server => server.GetProperty("node_id").GetString() ?? string.Empty)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Calls the API of a node with the root token. The token is read inside the container, so it never leaves it.
    /// </summary>
    /// <param name="node">The node to call.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The API path, without the version.</param>
    /// <param name="body">The request body, or an empty string for none.</param>
    /// <param name="cancellationToken">The token to cancel with.</param>
    /// <returns>The answer, or <see langword="null"/> when the call failed.</returns>
    internal async Task<string?> AsRoot(Node node, string method, string path, string body, CancellationToken cancellationToken)
    {
        var result = await Exec(
            "curl -fsSL --max-time 5 -H \"X-Vault-Token: $(cat \"/secrets/$5/rootToken\")\" -X \"$2\" ${4:+-d \"$4\"} \"$1/v1/$3\"",
            cancellationToken,
            node.Address,
            method,
            path,
            body,
            KeysSecret);
        return result.ExitCode == 0L ? result.Stdout : null;
    }

    /// <summary>
    /// Polls a condition until it holds or a deadline passes. Vault and the helper have no completion notification.
    /// </summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <param name="cancellationToken">The token to cancel with.</param>
    /// <returns><see langword="true"/> when the condition held before the deadline.</returns>
    internal static async Task<bool> WaitFor(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(90));
        using var interval = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            do
            {
                if (await condition())
                {
                    return true;
                }
            }
            while (await interval.WaitForNextTickAsync(deadline.Token));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            return false;
        }

        return false;
    }

    Task<ExecResult> Exec(string script, CancellationToken cancellationToken, params string[] arguments) =>
        _toolbox!.ExecAsync(["/bin/bash", "-c", script, "spec", .. arguments], cancellationToken);

    async Task Run(string script, CancellationToken cancellationToken, params string[] arguments) =>
        (await Exec(script, cancellationToken, arguments)).ExitCode.ShouldEqual(0L);

    internal sealed record SealState(bool Initialized, bool Sealed, string? ClusterId);

    /// <summary>
    /// One Vault node with its data volume and its helper, as one pod of the StatefulSet.
    /// </summary>
    internal sealed class Node : IAsyncDisposable
    {
        readonly ManagedVaultBootstrap _bootstrap;
        readonly int _ordinal;
        IVolume _data;
        IContainer _vault;
        IContainer _helper;

        internal Node(ManagedVaultBootstrap bootstrap, int ordinal)
        {
            _bootstrap = bootstrap;
            _ordinal = ordinal;
            _data = CreateData();
            _vault = CreateVault();
            _helper = CreateHelper();
        }

        internal string Address => $"http://{Host}:{ManagedVault.Port}";

        string PodName => $"{_bootstrap._names.Vault}-{_ordinal}";

        string Host => $"{PodName}.{_bootstrap._names.VaultNodes}.{Namespace}.svc.cluster.local";

        public async ValueTask DisposeAsync()
        {
            await _helper.DisposeAsync();
            await _vault.DisposeAsync();
            await _data.DisposeAsync();
        }

        internal async Task Start(CancellationToken cancellationToken)
        {
            await _vault.StartAsync(cancellationToken);
            await _helper.StartAsync(cancellationToken);
        }

        internal async Task Stop(CancellationToken cancellationToken)
        {
            await _helper.StopAsync(cancellationToken);
            await _vault.StopAsync(cancellationToken);
        }

        internal async Task RestartVault(CancellationToken cancellationToken)
        {
            await _vault.StopAsync(cancellationToken);
            await _vault.StartAsync(cancellationToken);
        }

        /// <summary>
        /// Replaces both containers, and the data volume too when it is lost.
        /// </summary>
        /// <param name="loseData">Whether the node comes back with an empty volume.</param>
        /// <returns>A task that completes when the node is replaced. It is not started.</returns>
        internal async Task Recreate(bool loseData)
        {
            await _helper.DisposeAsync();
            await _vault.DisposeAsync();
            if (loseData)
            {
                await _data.DisposeAsync();
                _data = CreateData();
            }

            _vault = CreateVault();
            _helper = CreateHelper();
        }

        /// <summary>
        /// Gets the output of the helper. It may hold a key when the script is wrong, so callers only ever test it and never print it.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel with.</param>
        /// <returns>The output and the error output of the helper.</returns>
        internal async Task<string> HelperOutput(CancellationToken cancellationToken)
        {
            var (stdout, stderr) = await _helper.GetLogsAsync(ct: cancellationToken);
            return stdout + stderr;
        }

        static IVolume CreateData() => new VolumeBuilder().WithLogger(NullLogger.Instance).Build();

        static byte[] Script(string script) => Encoding.UTF8.GetBytes(script.ReplaceLineEndings("\n"));

        IContainer CreateVault()
        {
            var configPath = $"/vault/config/{ManagedVault.ConfigFile}";
            return new ContainerBuilder(ManagedVaultRestart.Image)
                .WithLogger(NullLogger.Instance)
                .WithNetwork(_bootstrap._network)
                .WithNetworkAliases(Host)
                .WithEnvironment("VAULT_ADDR", ManagedVaultRestart.LocalAddress)
                .WithEnvironment("VAULT_API_ADDR", Address)
                .WithEnvironment("VAULT_CLUSTER_ADDR", $"http://{Host}:{ManagedVault.ClusterPort}")
                .WithEnvironment("VAULT_RAFT_NODE_ID", PodName)
                .WithResourceMapping(Encoding.UTF8.GetBytes(ManagedVault.Configuration(_bootstrap._production)), configPath)
                .WithVolumeMount(_data, "/vault/data")

                // Docker does not apply the pod's fsGroup to the data volume.
                .WithEntrypoint("/bin/sh", "-c")
                .WithCommand($"chown 100:1000 /vault/data && exec su-exec 100:1000 vault server -config={configPath}")
                .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("wget", "-q", "-T", "5", "-O", "/dev/null", $"{ManagedVaultRestart.LocalAddress}/v1/sys/seal-status"))
                .Build();
        }

        IContainer CreateHelper() => new ContainerBuilder(ManagedVault.BootstrapImage)
            .WithLogger(NullLogger.Instance)
            .WithNetwork(_bootstrap._network)
            .WithVolumeMount(_bootstrap._secrets, "/secrets")
            .WithCreateParameterModifier(parameters => parameters.HostConfig.Init = true)
            .WithEnvironment("VAULT_ADDR", Address)
            .WithEnvironment("NAMESPACE", Namespace)
            .WithEnvironment("POD_NAME", PodName)
            .WithEnvironment("KEYS_SECRET", _bootstrap.KeysSecret)
            .WithEnvironment("CHRONICLE_SECRET", _bootstrap.ChronicleSecret)
            .WithEnvironment("TIER", _bootstrap._production.Spec.Vault.Managed.Tier)
            .WithEnvironment("UNSEAL", "secret")
            .WithResourceMapping(Script(Kubectl), "/fixture/kubectl")
            .WithResourceMapping(Script(BootstrapScripts.Vault), "/fixture/bootstrap.sh")
            .WithEntrypoint("/bin/bash", "-c")
            .WithCommand("mkdir -p /stub && cp /fixture/kubectl /stub/kubectl && chmod +x /stub/kubectl && PATH=\"/stub:$PATH\" exec /bin/bash /fixture/bootstrap.sh")
            .Build();
    }
}
