// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// What a product declared for one environment.
/// </summary>
/// <param name="Environment">The environment.</param>
/// <param name="Kinds">The kinds of email the product sends.</param>
/// <param name="BrandColor">The brand color of its emails.</param>
/// <param name="Footer">The footer of its emails.</param>
/// <param name="SenderName">The display name its emails come from.</param>
public record EnvironmentEmailKinds(string Environment, IReadOnlyList<DeclaredEmailKind> Kinds, string BrandColor, string Footer, string SenderName);
