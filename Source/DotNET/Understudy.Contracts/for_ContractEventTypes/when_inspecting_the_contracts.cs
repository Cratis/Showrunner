// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Understudy.Contracts.Backups;

namespace Cratis.Showrunner.Understudy.Contracts.for_ContractEventTypes;

/// <summary>
/// Stage Manager publishes what it does through the outbox of an event store, and is asked for a file of a backup, and given its recovery certificate, through the two requests it understands, so every
/// contract is a public event, and none claims an origin store.
/// </summary>
public class when_inspecting_the_contracts : Specification
{
    Type[] _eventTypes = [];

    void Because() => _eventTypes =
    [
        .. typeof(UnderstudyBackupTaken).Assembly.GetTypes().Where(type => Attribute.IsDefined(type, typeof(EventTypeAttribute))),
    ];

    [Fact] void should_find_the_eight_facts_and_the_two_requests() => Assert.Equal(10, _eventTypes.Length);
    [Fact] void should_name_the_contracts() => Assert.Equal(
        ["BackupDownloadRequested", "BackupDownloaded", "BackupFailed", "BackupFilesListed", "RecoveryCertificatePublished", "RehearsalFailed", "RehearsalPassed", "RestoreCompleted", "RestoreFailed", "UnderstudyBackupTaken"],
        _eventTypes.Select(type => type.Name).Order(StringComparer.Ordinal));
    [Fact] void should_publish_every_contract() => Assert.All(_eventTypes, type => Assert.True(Attribute.IsDefined(type, typeof(PublicAttribute), false), type.Name));
    [Fact] void should_not_declare_an_origin_store_on_the_assembly() => Assert.False(Attribute.IsDefined(typeof(UnderstudyBackupTaken).Assembly, typeof(EventStoreAttribute)));
    [Fact] void should_not_declare_an_origin_store_on_any_contract() => Assert.DoesNotContain(_eventTypes, type => type.GetEventStoreName() is not null);
}
#endif
