// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_UnderstudyWorkload;

public class when_no_vault_ca_bundle_is_named : Specification
{
    /// <summary>
    /// The full serialized CronJob before adding the CA bundle setting.
    /// </summary>
    const string Expected = """
        {"apiVersion":"batch/v1","kind":"CronJob","metadata":{"labels":{"app.kubernetes.io/name":"understudy","app.kubernetes.io/instance":"ledger-backups","app.kubernetes.io/part-of":"showrunner","app.kubernetes.io/managed-by":"stage-manager","showrunner.cratis.io/understudy":"ledger-backups","showrunner.cratis.io/understudy-job":"keys"},"name":"ledger-backups-keys","namespace":"apps","ownerReferences":[{"apiVersion":"showrunner.cratis.io/v1alpha1","blockOwnerDeletion":true,"controller":true,"kind":"Understudy","name":"ledger-backups","uid":"d0a1f5f2-6b0e-4c39-9e43-2f5f0c4a1b7e"}]},"spec":{"concurrencyPolicy":"Forbid","failedJobsHistoryLimit":5,"jobTemplate":{"metadata":{"labels":{"app.kubernetes.io/name":"understudy","app.kubernetes.io/instance":"ledger-backups","app.kubernetes.io/part-of":"showrunner","app.kubernetes.io/managed-by":"stage-manager","showrunner.cratis.io/understudy":"ledger-backups","showrunner.cratis.io/understudy-job":"keys"}},"spec":{"backoffLimit":0,"template":{"metadata":{"labels":{"app.kubernetes.io/name":"understudy","app.kubernetes.io/instance":"ledger-backups","app.kubernetes.io/part-of":"showrunner","app.kubernetes.io/managed-by":"stage-manager","showrunner.cratis.io/understudy":"ledger-backups","showrunner.cratis.io/understudy-job":"keys"}},"spec":{"containers":[{"args":["understudy","keys"],"env":[{"name":"UNDERSTUDY_CONFIG","value":"{\u0022kind\u0022:\u0022keys\u0022,\u0022production\u0022:\u0022ledger\u0022,\u0022chronicleVersion\u0022:\u002219.148.0\u0022,\u0022databasePrefix\u0022:\u0022\u0022,\u0022databases\u0022:[\u0022{eventStore}\\u002Bjobs\\u002B{namespace}\u0022,\u0022orleans\u0022],\u0022hasVault\u0022:true,\u0022retention\u0022:{\u0022hourly\u0022:24,\u0022daily\u0022:7,\u0022weekly\u0022:4,\u0022monthly\u0022:0,\u0022yearly\u0022:0,\u0022maxAgeDays\u0022:35},\u0022storage\u0022:{\u0022provider\u0022:\u0022S3\u0022,\u0022endpoint\u0022:\u0022https://objects.example.com\u0022,\u0022region\u0022:\u0022se-sto1\u0022,\u0022bucket\u0022:\u0022ledger-backups\u0022,\u0022prefix\u0022:\u0022\u0022,\u0022pathStyle\u0022:true,\u0022blobServiceUrl\u0022:\u0022\u0022,\u0022volumeClaimName\u0022:\u0022\u0022,\u0022credentialsSecretName\u0022:\u0022backup-credentials\u0022},\u0022keysStorage\u0022:{\u0022provider\u0022:\u0022S3\u0022,\u0022endpoint\u0022:\u0022https://objects.example.com\u0022,\u0022region\u0022:\u0022se-sto1\u0022,\u0022bucket\u0022:\u0022ledger-keys\u0022,\u0022prefix\u0022:\u0022\u0022,\u0022pathStyle\u0022:true,\u0022blobServiceUrl\u0022:\u0022\u0022,\u0022volumeClaimName\u0022:\u0022\u0022,\u0022credentialsSecretName\u0022:\u0022keys-credentials\u0022},\u0022keysMaxAgeDays\u0022:35,\u0022vaultAddress\u0022:\u0022https://vault.example:8200\u0022,\u0022systemDatabaseName\u0022:\u0022\u0022,\u0022legacyStorage\u0022:null}"},{"name":"UNDERSTUDY_WORK","value":"/work"},{"name":"UNDERSTUDY_CHRONICLE_CONNECTION","valueFrom":{"secretKeyRef":{"key":"connectionString","name":"ledger-chronicle-connection"}}},{"name":"UNDERSTUDY_KEYS_STORAGE_ACCESS_KEY","valueFrom":{"secretKeyRef":{"key":"accessKey","name":"keys-credentials"}}},{"name":"UNDERSTUDY_KEYS_STORAGE_SECRET_KEY","valueFrom":{"secretKeyRef":{"key":"secretKey","name":"keys-credentials"}}},{"name":"UNDERSTUDY_VAULT_TOKEN","valueFrom":{"secretKeyRef":{"key":"token","name":"vault-reader"}}},{"name":"UNDERSTUDY_KEYS_CERTIFICATE","valueFrom":{"secretKeyRef":{"key":"certificate.pem","name":"customer-certificate"}}}],"image":"understudy:1.2.3","name":"understudy","securityContext":{"allowPrivilegeEscalation":false,"capabilities":{"drop":["ALL"]},"readOnlyRootFilesystem":true},"volumeMounts":[{"mountPath":"/work","name":"work"}]}],"restartPolicy":"Never","securityContext":{"runAsNonRoot":true,"seccompProfile":{"type":"RuntimeDefault"}},"volumes":[{"emptyDir":{"sizeLimit":"10Gi"},"name":"work"}]}}}},"schedule":"0 2 * * *","startingDeadlineSeconds":3600,"successfulJobsHistoryLimit":3,"suspend":false}}
        """;

    string _actual;

    void Because()
    {
        var spec = UnderstudySamples.Spec();
        spec.Keys = UnderstudySamples.Keys();
        var understudy = UnderstudySamples.Understudy(spec);
        var cronJob = UnderstudyWorkload.KeysCronJob(understudy, UnderstudySamples.Production(vault: true), new("understudy:1.2.3"));
        _actual = KubernetesJson.Serialize(cronJob);
    }

    [Fact] void should_keep_the_keys_cron_job_unchanged() => _actual.ShouldEqual(Expected);
}
#endif
