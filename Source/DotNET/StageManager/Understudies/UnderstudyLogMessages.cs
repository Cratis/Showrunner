// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies;

/// <summary>
/// Log messages of the Understudy reconciliation and of its backup jobs. None of them carries a secret value, a key or a tenant's data.
/// </summary>
public static partial class UnderstudyLogMessages
{
    [LoggerMessage(LogLevel.Information, "Understudy {Namespace}/{Understudy} is {Phase}")]
    internal static partial void UnderstudyPhase(this ILogger logger, string @namespace, string understudy, UnderstudyPhase phase);

    [LoggerMessage(LogLevel.Error, "Reconciling Understudy {Namespace}/{Understudy} failed")]
    internal static partial void ReconciliationFailed(this ILogger logger, string @namespace, string understudy, Exception exception);

    [LoggerMessage(LogLevel.Information, "Backup plan of {Production}: {Databases} database(s) to back up, {Unclaimed} unclaimed")]
    internal static partial void PlanMade(this ILogger logger, string production, int databases, int unclaimed);

    [LoggerMessage(LogLevel.Information, "Backed up {Production}/{EventStore}/{Namespace}: {Files} file(s), {Bytes} bytes")]
    internal static partial void ScopeBackedUp(this ILogger logger, string production, string eventStore, string @namespace, int files, long bytes);

    [LoggerMessage(LogLevel.Error, "Backup of {Production}/{EventStore}/{Namespace} failed: {Reason}")]
    internal static partial void ScopeFailed(this ILogger logger, string production, string eventStore, string @namespace, string reason);

    [LoggerMessage(LogLevel.Information, "Pruned {Production}: {Kept} kept, {Pruned} pruned, {Orphans} orphaned run(s) removed")]
    internal static partial void Pruned(this ILogger logger, string production, int kept, int pruned, int orphans);

    [LoggerMessage(LogLevel.Error, "Key backups of {Production} are refused: {Reason}")]
    internal static partial void KeyBackupsRefused(this ILogger logger, string production, string reason);

    [LoggerMessage(LogLevel.Information, "Backed up the keys of {Production}/{EventStore}/{Namespace}")]
    internal static partial void KeysBackedUp(this ILogger logger, string production, string eventStore, string @namespace);

    [LoggerMessage(LogLevel.Error, "The job kind '{Kind}' is not supported. Use backup, keys, vault-snapshot or import-legacy")]
    internal static partial void JobKindNotSupported(this ILogger logger, string kind);

    [LoggerMessage(LogLevel.Error, "The {Kind} job failed ({Type}): {Message}")]
    internal static partial void JobFailed(this ILogger logger, string kind, string type, string message);

    [LoggerMessage(LogLevel.Warning, "The metrics endpoint could not listen on port {Port} ({Type}); metrics are not served")]
    internal static partial void MetricsEndpointNotStarted(this ILogger logger, int port, string type);

    [LoggerMessage(LogLevel.Error, "The legacy archive of scope {Scope} in slot {Slot} was not imported ({Type}): {Message}")]
    internal static partial void LegacyArchiveNotImported(this ILogger logger, string scope, string slot, string type, string message);

    [LoggerMessage(LogLevel.Information, "Imported the legacy backups of {Production}: {Imported} run(s) written, {Already} already there, {NotKept} not kept by retention, {Problems} problem(s)")]
    internal static partial void LegacyImportFinished(this ILogger logger, string production, int imported, int already, int notKept, int problems);

    [LoggerMessage(LogLevel.Warning, "The outcome of job {Job} of Understudy {Namespace}/{Understudy} could not be published ({Type}); it is tried again on the next pass")]
    internal static partial void ReportingFailed(this ILogger logger, string @namespace, string understudy, string job, string type);

    [LoggerMessage(LogLevel.Information, "Appended {Fact} to the outbox")]
    internal static partial void FactAppended(this ILogger logger, string fact);

    [LoggerMessage(LogLevel.Warning, "A request for a file of {Production} at inbox position {Sequence} was ignored: it expired, is for another Production, or names an address the Understudy may not send to")]
    internal static partial void DownloadIgnored(this ILogger logger, string production, long sequence);

    [LoggerMessage(LogLevel.Warning, "A request for a file of {Production} names a backup or a file the catalog does not hold")]
    internal static partial void DownloadNotInTheCatalog(this ILogger logger, string production);

    [LoggerMessage(LogLevel.Warning, "Sending a requested file of {Production} failed ({Type})")]
    internal static partial void DownloadFailed(this ILogger logger, string production, string type);

    [LoggerMessage(LogLevel.Warning, "A pass over the requests for files failed ({Type})")]
    internal static partial void DownloadPassFailed(this ILogger logger, string type);

    [LoggerMessage(LogLevel.Information, "The Understudy {Understudy} enrolled with Stagedoor: {Outcome}")]
    internal static partial void StagedoorEnrollment(this ILogger logger, string understudy, string outcome);

    [LoggerMessage(LogLevel.Information, "The Understudy {Understudy} renewed its Stagedoor identity: {Outcome}")]
    internal static partial void StagedoorRenewal(this ILogger logger, string understudy, string outcome);

    [LoggerMessage(LogLevel.Warning, "The Understudy {Understudy} could not reach Stagedoor ({Type})")]
    internal static partial void StagedoorUnreachable(this ILogger logger, string understudy, string type);

    [LoggerMessage(LogLevel.Warning, "Refused the request {Request} from Stagedoor: no backup of this Understudy lists that file")]
    internal static partial void StagedoorRequestRefused(this ILogger logger, string request);

    [LoggerMessage(LogLevel.Information, "Kept the recovery certificate Cratis Direct holds for the Understudy {Understudy}")]
    internal static partial void RecoveryCertificateKept(this ILogger logger, string understudy);

    [LoggerMessage(LogLevel.Warning, "Could not take the recovery certificate of the Understudy {Understudy} from Cratis Direct ({Type})")]
    internal static partial void RecoveryCertificateFailed(this ILogger logger, string understudy, string type);

    [LoggerMessage(LogLevel.Information, "Took the Vault snapshot of {Production}")]
    internal static partial void VaultSnapshotTaken(this ILogger logger, string production);
}
