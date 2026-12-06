// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.Stagedoor.Client;

namespace Cratis.Showrunner.Stagedoor.given;

/// <summary>
/// A component that enrolls with the authority and keeps its identity in a temporary directory.
/// </summary>
public class a_component : an_authority
{
    protected AuthorityTransport _transport;
    protected FileIdentityStore _identities;
    protected StagedoorClient _client;
    protected string _directory;

    void Establish()
    {
        _directory = Path.Combine(Path.GetTempPath(), "stagedoor-" + Guid.NewGuid().ToString("N"));
        _transport = new(_authority);
        _identities = new(_directory);
        _client = new(_transport, _identities, _time);
    }

    void Destroy()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }
}
#endif
