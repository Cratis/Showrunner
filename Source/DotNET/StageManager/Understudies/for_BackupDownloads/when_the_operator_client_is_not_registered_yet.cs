// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads;

public class when_the_operator_client_is_not_registered_yet : a_download_service
{
    void Establish()
    {
        _cluster.Production!.Status.Conditions = [];
        _cluster.AddSecret(_cluster.Production.Status.ConnectionSecretName, "connectionString", "chronicle://applications");
        Queue(Request());
    }

    Task Because() => Serve();

    [Fact] void should_not_send_a_backup() => (_sent, _uploader.Uploads.Count).ShouldEqual((0, 0));
    [Fact] void should_not_read_the_inbox() => _inbox.Connections.ShouldBeEmpty();
}
#endif
