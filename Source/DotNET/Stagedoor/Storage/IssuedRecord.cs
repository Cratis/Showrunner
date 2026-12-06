// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Storage;

/// <summary>
/// A certificate the authority issued.
/// </summary>
/// <param name="Serial">The serial, as hex.</param>
/// <param name="EnrollmentId">The enrollment it came from.</param>
/// <param name="Environment">The environment.</param>
/// <param name="Role">The role.</param>
/// <param name="NotBefore">When it starts.</param>
/// <param name="NotAfter">When it ends.</param>
/// <param name="Revoked">Whether it was revoked.</param>
public sealed record IssuedRecord(string Serial, Guid EnrollmentId, Guid Environment, string Role, DateTimeOffset NotBefore, DateTimeOffset NotAfter, bool Revoked);
