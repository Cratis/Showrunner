// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when an operator decided to define the template of an email kind in a language. It is the operator side's own
/// fact, in the stream of the product; the outbox publishes it as <c>EmailTemplateDefined</c>.
/// </summary>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Preview">The preview text; empty for none.</param>
/// <param name="Body">The body.</param>
/// <param name="RequestId">The id of the decision, which a refusal by the product names.</param>
[EventType]
public record EmailTemplateDecided(string Environment, string Kind, string Language, string Subject, string Preview, string Body, string RequestId);
