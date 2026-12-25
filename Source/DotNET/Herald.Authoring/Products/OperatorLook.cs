// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// The look the operator set for a product.
/// </summary>
/// <param name="Environment">The environment the look is for.</param>
/// <param name="BrandColor">The brand color.</param>
/// <param name="Footer">The footer.</param>
/// <param name="RequestId">The id of the decision, which a refusal by the product names.</param>
public record OperatorLook(string Environment, string BrandColor, string Footer, string RequestId);
