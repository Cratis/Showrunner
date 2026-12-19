// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Sending;

/// <summary>
/// Recorded when one instance of the application takes an attempt to deliver an email, before it hands the email to the
/// transport. Only one instance can record a given attempt, so an email is sent once however many instances deliver. An
/// attempt that has no outcome <see cref="EmailRetryOptions.AttemptTimeout"/> after it occurred counts as abandoned.
/// </summary>
/// <param name="EmailId">The email.</param>
/// <param name="Attempt">The attempt that was taken.</param>
/// <remarks>
/// Every instance records the same content for the same attempt, so the event log reports the second as already appended
/// instead of refusing a different event under the same key.
/// </remarks>
[EventType]
public record EmailAttemptStarted(EmailId EmailId, int Attempt);
