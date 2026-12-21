// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.GuestList.Authoring.given;

/// <summary>
/// Shared settings of the specifications that build read models through Chronicle's testing support.
/// </summary>
public static class ChronicleSpecs
{
    /// <summary>
    /// The name of the collection those specifications run in. Chronicle's testing support builds read models through a
    /// process-wide store whose event schemas are not safe to read from two specifications at once, so they run one at a time.
    /// </summary>
    public const string Collection = "Chronicle testing store";
}
#endif
