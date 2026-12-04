// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Import;

/// <summary>
/// What an import of legacy archives did.
/// </summary>
/// <param name="Imported">The backup runs written.</param>
/// <param name="AlreadyImported">The backup runs that were there from an earlier import.</param>
/// <param name="NotKept">The archives the retention policy would not keep, which are left where they are.</param>
/// <param name="KeyFilesSkipped">The files of keys in clear text found inside archives, which are never copied.</param>
/// <param name="Problems">The archives that could not be imported, each with why in terms of the kind of failure and never of what the archive holds.</param>
public record LegacyImportReport(int Imported, int AlreadyImported, int NotKept, int KeyFilesSkipped, IReadOnlyList<string> Problems)
{
    /// <summary>
    /// Gets whether every archive that should be imported is.
    /// </summary>
    public bool Succeeded => Problems.Count == 0;
}
