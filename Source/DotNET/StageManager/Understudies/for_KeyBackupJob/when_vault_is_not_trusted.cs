// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;
using Cratis.Showrunner.StageManager.Understudies.Jobs;
using Cratis.Showrunner.StageManager.Understudies.Keys;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_vault_is_not_trusted : a_vault_with_keys
{
    Exception _failure;
    VaultNotTrusted _rejection;

    void Establish() => _rejection = new(new Uri(_configuration.VaultAddress), "UntrustedRoot", new HttpRequestException());

    async Task Because()
    {
        var vault = Substitute.For<IVaultKeyReader>();
        vault.ReadTreeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<VaultSecret>>(_rejection));
        var directory = new FakeChronicleDirectory(new([new("Studio", ["acme"])]));
        var job = new KeyBackupJob(_storage, directory, vault, _publicCertificate, new FixedTimeProvider(_now), Substitute.For<ILogger<KeyBackupJob>>());
        _failure = await Catch.Exception(() => job.RunAsync(_configuration, CancellationToken.None));
    }

    [Fact] void should_leave_the_tls_failure_for_the_job_runner() => _failure.ShouldEqual(_rejection);
    [Fact] void should_store_nothing() => _storage.Keys.ShouldBeEmpty();
}
#endif
