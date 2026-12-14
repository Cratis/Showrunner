// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;

namespace Cratis.Showrunner.GuestList.Roles;

/// <summary>
/// The exception that is thrown when the facts about the roles of a product could not be appended to its outbox.
/// </summary>
/// <param name="product">The product.</param>
/// <param name="result">What appending came to.</param>
public class RolesNotReported(Product product, IAppendResult result)
    : Exception($"The roles declared by product '{product}' could not be reported: {result.Errors.Count()} error(s) and {result.ConstraintViolations.Count()} constraint violation(s).");
