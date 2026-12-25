// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when a product declared which email kinds it sends. It is the operator side's own record of the public
/// <c>EmailKindsDeclared</c> the product published, kept in the stream of the product.
/// </summary>
/// <param name="Environment">The environment the product runs in.</param>
/// <param name="Kinds">The kinds of email the product sends.</param>
/// <param name="BrandColor">The brand color of its emails.</param>
/// <param name="Footer">The footer of its emails.</param>
/// <param name="SenderName">The display name its emails come from.</param>
[EventType]
public record ProductDeclaredEmailKinds(string Environment, IReadOnlyList<DeclaredEmailKind> Kinds, string BrandColor, string Footer, string SenderName);
