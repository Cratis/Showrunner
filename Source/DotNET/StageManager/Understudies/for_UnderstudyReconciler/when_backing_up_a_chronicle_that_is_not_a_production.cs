// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Storage;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyReconciler;

/// <summary>
/// The Chronicle is run by something else: the Understudy backs up the databases it names, files the backups under the name it gives, and neither looks for a Production nor creates one.
/// </summary>
public class when_backing_up_a_chronicle_that_is_not_a_production : an_understudy_reconciliation
{
    protected override UnderstudySpec CreateSpec()
    {
        var spec = UnderstudySamples.Spec();
        spec.ProductionRef = string.Empty;
        spec.Storage.Prefix = "understudy/";
        spec.Target = new()
        {
            Name = "studio",
            ChronicleVersion = "19.208.1",
            ChronicleConnectionSecretName = "chronicle-connection",
            DatabaseConnectionSecretName = "mongo-connection"
        };
        spec.LegacyImport = new() { Storage = new() { Provider = ObjectStorageProviders.Volume, VolumeClaimName = "db-backups" }, SupplementalGroups = [1001] };
        return spec;
    }

    void Prepare() => _cluster.Production = null;

    V1Container Container => BackupCronJob!.Spec.JobTemplate.Spec.Template.Spec.Containers.Single();

    V1Job ImportJob => _cluster.Created.OfType<V1Job>().Single();

    UnderstudyJobConfiguration Configuration => UnderstudyJobConfiguration.FromJson(Container.Env.Single(variable => variable.Name == UnderstudyJobEnvironment.Configuration).Value);

    async Task Because() => await Reconcile();

    [Fact] void should_not_be_blocked_for_want_of_a_production() => _phase.ShouldNotEqual(UnderstudyPhase.Blocked);
    [Fact] void should_schedule_the_database_backups() => BackupCronJob.ShouldNotBeNull();
    [Fact] void should_not_name_secrets_stage_manager_did_not_create() => _understudy.Status.Conditions.Any(condition => condition.Type == "ProductionSecretsIncluded").ShouldBeFalse();
    [Fact] void should_read_the_chronicle_from_the_secret_it_names() => Container.Env.Single(variable => variable.Name == UnderstudyJobEnvironment.ChronicleConnection).ValueFrom.SecretKeyRef.Name.ShouldEqual("chronicle-connection");
    [Fact] void should_read_the_database_from_the_secret_it_names() => Container.Env.Single(variable => variable.Name == UnderstudyJobEnvironment.MongoDBConnection).ValueFrom.SecretKeyRef.Name.ShouldEqual("mongo-connection");
    [Fact] void should_file_the_backups_under_its_name() => Configuration.Production.ShouldEqual("studio");
    [Fact] void should_record_the_chronicle_version() => Configuration.ChronicleVersion.ShouldEqual("19.208.1");
    [Fact] void should_confine_the_job_to_the_prefix() => Configuration.Storage.Prefix.ShouldEqual("understudy/");
    [Fact] void should_create_one_job_that_imports_the_old_archives() => ImportJob.Metadata.Name.ShouldEqual("ledger-backups-legacy-import");
    [Fact] void should_start_the_import() => string.Join(' ', ImportJob.Spec.Template.Spec.Containers.Single().Args).ShouldEqual("understudy import-legacy");
    [Fact] void should_mount_the_old_archives_read_only() => ImportJob.Spec.Template.Spec.Containers.Single().VolumeMounts.Single(mount => mount.MountPath == UnderstudyJobEnvironment.LegacyVolumePath).ReadOnlyProperty.ShouldEqual(true);
    [Fact] void should_add_the_import_to_the_group_that_can_read_the_old_archives() => ImportJob.Spec.Template.Spec.SecurityContext.SupplementalGroups.ShouldContainOnly([(long?)1001]);
    [Fact] void should_still_run_the_import_as_a_non_root_user() => ImportJob.Spec.Template.Spec.SecurityContext.RunAsNonRoot.ShouldEqual(true);
    [Fact] void should_not_add_the_backup_job_to_that_group() => (BackupCronJob!.Spec.JobTemplate.Spec.Template.Spec.SecurityContext.SupplementalGroups?.Count ?? 0).ShouldEqual(0);
    [Fact] void should_not_hand_the_database_to_the_import() => ImportJob.Spec.Template.Spec.Containers.Single().Env.Any(variable => variable.Name == UnderstudyJobEnvironment.MongoDBConnection).ShouldBeFalse();
}
#endif
