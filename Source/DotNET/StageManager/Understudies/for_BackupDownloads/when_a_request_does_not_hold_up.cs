// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads;

/// <summary>
/// Nothing a request says may make the Understudy send a backup somewhere it was not told it may, for a backup that is not its own, or after the request ran out.
/// </summary>
public class when_a_request_does_not_hold_up : a_download_service
{
    void Establish()
    {
        Queue(Request(endpoint: "https://elsewhere.example/transfers/abc"), 1);
        Queue(Request(endpoint: $"http://{Host}/transfers/abc"), 2);
        Queue(Request(endpoint: $"https://user:pass@{Host}/transfers/abc"), 3);
        Queue(Request(endpoint: $"https://{Host}.evil.example/transfers/abc"), 4);
        Queue(Request(validFor: TimeSpan.FromSeconds(-1)), 5);
        Queue(Request(production: "another-production"), 6);
        Queue(Request(file: "../other/manifest.json"), 7);
        Queue(Request(file: "Unlisted.archive.gz"), 8);
        Queue(Request(backup: "studio/Studio/acme/20200101T000000Z"), 9);
    }

    async Task Because() => await Serve();

    [Fact] void should_send_nothing() => _uploader.Uploads.ShouldBeEmpty();
    [Fact] void should_report_nothing_as_downloaded() => _sink.Facts.Select(fact => fact.Type).ShouldNotContain("BackupDownloaded");
    [Fact] void should_not_come_back_to_them() => _understudy.Status.LastRequestSequence.ShouldEqual(9);
}
#endif
