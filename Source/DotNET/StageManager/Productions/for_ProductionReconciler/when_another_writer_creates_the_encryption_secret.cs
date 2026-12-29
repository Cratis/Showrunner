// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text;
using Cratis.Showrunner.StageManager.Productions.given;

namespace Cratis.Showrunner.StageManager.Productions.for_ProductionReconciler;

public class when_another_writer_creates_the_encryption_secret : a_production_reconciliation
{
    const string Secret = "ledger-chronicle-encryption";
    const string Prefix = "Cratis__Chronicle__EncryptionCertificate__";
    const string MountPath = "/run/secrets/chronicle-encryption";

    async Task Because()
    {
        _cluster.ConcurrentSecret = new()
        {
            Metadata = new() { Name = Secret, NamespaceProperty = "apps" },
            Data = new Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                ["active.p12"] = [0xff],
                ["active.password"] = Encoding.UTF8.GetBytes(GeneratedSecret.New()),
                ["previous-0.p12"] = [0xfe],
                ["previous-0.password"] = Encoding.UTF8.GetBytes(GeneratedSecret.New()),
                ["previous-1.p12"] = [0xfd],
                ["previous-1.password"] = Encoding.UTF8.GetBytes(GeneratedSecret.New())
            }
        };
        await Reconcile();
    }

    [Fact] void should_keep_the_winners_active_certificate() => _cluster.AppliedNamed<V1Secret>(Secret)!.Data["active.p12"].AsSpan().SequenceEqual(new byte[] { 0xff }).ShouldBeTrue();
    [Fact] void should_project_both_previous_certificates_in_order() =>
        string.Join(',', Chronicle!.Spec.Template.Spec.Volumes.Single(volume => volume.Secret?.SecretName == Secret).Secret.Items.Select(item => item.Key))
            .ShouldEqual("active.p12,previous-0.p12,previous-1.p12");
    [Fact] void should_mount_the_certificate_volume_read_only() => ChronicleContainer.VolumeMounts.Single(mount => mount.MountPath == MountPath).ReadOnlyProperty.ShouldEqual(true);
    [Fact] void should_make_the_certificate_files_readable_only_by_owner_and_group() => Chronicle!.Spec.Template.Spec.Volumes.Single(volume => volume.Secret?.SecretName == Secret).Secret.DefaultMode.ShouldEqual(0x120);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void should_use_the_previous_certificate_and_its_password(int index)
    {
        Environment($"{Prefix}Previous__{index}__CertificatePath")!.Value.ShouldEqual($"{MountPath}/previous-{index}.p12");
        var password = Environment($"{Prefix}Previous__{index}__CertificatePassword")!.ValueFrom.SecretKeyRef;
        password.Name.ShouldEqual(Secret);
        password.Key.ShouldEqual($"previous-{index}.password");
    }
}
#endif
