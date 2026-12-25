// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// The sender the operator set for a product.
/// </summary>
/// <param name="Environment">The environment the sender is for.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Address">The address the emails come from.</param>
/// <param name="ReplyTo">The address replies go to; empty for none.</param>
/// <param name="RequestId">The id of the decision, which a refusal by the product names.</param>
public record OperatorSender(string Environment, string DisplayName, string Address, string ReplyTo, string RequestId);
