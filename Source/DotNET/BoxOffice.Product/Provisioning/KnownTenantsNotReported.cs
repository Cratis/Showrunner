// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;

namespace Cratis.Showrunner.BoxOffice.Product.Provisioning;

/// <summary>
/// Thrown when the tenants the product has could not be reported to the operator.
/// </summary>
/// <param name="result">The result of the append.</param>
public class KnownTenantsNotReported(AppendResult result) : Exception($"The outbox refused the tenants the product has with {result.Errors.Count()} error(s) and {result.ConstraintViolations.Count()} constraint violation(s).");
