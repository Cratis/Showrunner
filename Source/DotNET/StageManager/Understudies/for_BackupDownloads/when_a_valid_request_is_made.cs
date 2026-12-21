// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Chronicle.Connections;
using Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads.given;

namespace Cratis.Showrunner.StageManager.Understudies.for_BackupDownloads;

public class when_a_valid_request_is_made : a_download_service
{
    void Establish() => Queue(Request());

    async Task Because() => await Serve();

    [Fact] void should_read_through_the_operator_client() => new ChronicleConnectionString(_inbox.Connections.Single()).Username.ShouldEqual("showrunner-operator");
    [Fact] void should_send_the_file() => _sent.ShouldEqual(1);
    [Fact] void should_send_it_to_the_address_in_the_request() => _uploader.Uploads.Single().Address.ToString().ShouldEqual($"https://{Host}/transfers/abc");
    [Fact] void should_send_it_as_it_is_stored() => _uploader.Uploads.Single().Content.ShouldEqual(_content);
    [Fact] void should_send_the_checksum_of_the_manifest() => _uploader.Uploads.Single().Sha256.ShouldEqual("abc123");
    [Fact] void should_report_that_it_was_downloaded() => _sink.Facts.Select(fact => fact.Type).ShouldContain("BackupDownloaded");
    [Fact] void should_remember_the_request_was_read() => _understudy.Status.LastRequestSequence.ShouldEqual(1);
    [Fact] void should_not_change_the_bucket() => (Data.Writes.Count(key => !key.EndsWith("manifest.json", StringComparison.Ordinal) && !key.EndsWith(".archive.gz", StringComparison.Ordinal)) + Data.Deletes.Count).ShouldEqual(0);
}
#endif
