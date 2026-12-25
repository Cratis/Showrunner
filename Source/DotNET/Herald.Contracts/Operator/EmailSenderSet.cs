// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to set who the emails of a product come from. It holds no credential: the mail server and its
/// password stay in the product's configuration and secrets.
/// </summary>
/// <param name="Environment">The environment the sender is for.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Address">The address the emails come from.</param>
/// <param name="ReplyTo">The address replies go to; empty for none.</param>
/// <param name="RequestId">The id of the request, which a refusal names.</param>
[EventType]
[Public]
[Audience]
public record EmailSenderSet(string Environment, string DisplayName, string Address, string ReplyTo, string RequestId);
