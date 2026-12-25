// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to define the template of an email kind in a language, replacing the product's own. Appended under the
/// product's id.
/// </summary>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Preview">The preview text; empty for none.</param>
/// <param name="Body">The body.</param>
/// <param name="RequestId">The id of the request, which a refusal names.</param>
[EventType]
[Public]
[Audience]
public record EmailTemplateDefined(string Environment, string Kind, string Language, string Subject, string Preview, string Body, string RequestId);
