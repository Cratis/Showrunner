// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Decisions;

/// <summary>
/// Recorded when an operator decided to remove its template of an email kind in a language. The outbox publishes it as
/// <c>EmailTemplateRemoved</c>.
/// </summary>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
[EventType]
public record EmailTemplateRemovalDecided(string Environment, string Kind, string Language);
