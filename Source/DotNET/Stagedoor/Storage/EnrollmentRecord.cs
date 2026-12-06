// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Stagedoor.Storage;

/// <summary>
/// A one-time enrollment for one role of one environment. Only a hash of its secret is kept.
/// </summary>
/// <param name="Id">The enrollment.</param>
/// <param name="Environment">The environment it is for.</param>
/// <param name="Role">The role it is for.</param>
/// <param name="SecretHash">The SHA-256 of the secret, as base64.</param>
/// <param name="CreatedAt">When it was made.</param>
/// <param name="ExpiresAt">When it can no longer be redeemed.</param>
/// <param name="CreatedBy">Who made it.</param>
/// <param name="Redeemed">Whether it was redeemed.</param>
/// <param name="Revoked">Whether it was revoked.</param>
public sealed record EnrollmentRecord(Guid Id, Guid Environment, string Role, string SecretHash, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, string CreatedBy, bool Redeemed, bool Revoked);
