// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob.given;
using Cratis.Showrunner.StageManager.Understudies.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_KeyBackupJob;

public class when_the_names_need_encoding : a_vault_with_keys
{
    const string Store = "Stüdio~@+=,:$-_.";
    const string NamespaceName = "acme #?%";
    const string CurrentKey = "encoded-key-material";

    void Establish() => _vault.Secrets["k1/St~C3~BCdio~7E@+=,:$-_~2E/acme~20~23~3F~25"] =
        [new() { Path = "k1/St~C3~BCdio~7E@+=,:$-_~2E/acme~20~23~3F~25/1", Data = new Dictionary<string, string> { ["key"] = CurrentKey } }];

    async Task Because() => await Run(directory: new FakeChronicleDirectory(new([new(Store, [NamespaceName])])));

    [Fact] void should_back_up_the_encoded_path_in_the_namespace_backup() => DecryptedKeys(Store, NamespaceName).ShouldContain(CurrentKey);
}
#endif
