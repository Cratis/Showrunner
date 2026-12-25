// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to remove its template of an email kind in a language, so the product's own template is used again.
/// </summary>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
[EventType]
[Public]
[Audience]
public record EmailTemplateRemoved(string Environment, string Kind, string Language);
