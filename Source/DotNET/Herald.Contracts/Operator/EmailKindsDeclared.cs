// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Published by a product, once per change, to tell its operator which email kinds it sends, in which languages and with
/// which values, together with the look of its emails and the display name of its sender. Appended under the product's id.
/// </summary>
/// <remarks>
/// It holds no recipient, no value of an email and no credential: not an address, not a password. The latest declaration
/// of an environment counts.
/// </remarks>
/// <param name="Environment">The environment the product runs in, such as <c>production</c>.</param>
/// <param name="Kinds">The kinds of email the product sends.</param>
/// <param name="BrandColor">The brand color of the emails, such as <c>#2563eb</c>.</param>
/// <param name="Footer">The footer of the emails.</param>
/// <param name="SenderName">The display name emails come from.</param>
[EventType]
[Public]
[Audience]
public record EmailKindsDeclared(string Environment, IReadOnlyList<DeclaredEmailKind> Kinds, string BrandColor, string Footer, string SenderName);
