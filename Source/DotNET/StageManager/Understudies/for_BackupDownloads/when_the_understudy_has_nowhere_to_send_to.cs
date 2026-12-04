// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads;

public class when_the_understudy_has_nowhere_to_send_to : a_download_service
{
    protected override UnderstudySpec CreateSpec()
    {
        var spec = base.CreateSpec();
        spec.Reporting!.TransferHost = string.Empty;
        return spec;
    }

    void Establish() => Queue(Request());

    async Task Because() => await Serve();

    [Fact] void should_send_nothing() => _uploader.Uploads.ShouldBeEmpty();
    [Fact] void should_not_even_read_the_requests() => _understudy.Status.LastRequestSequence.ShouldEqual(0);
}
#endif
