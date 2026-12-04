// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Understudies.Reporting;

/// <summary>
/// One place an Understudy reports to and takes requests from.
/// </summary>
/// <param name="EventStore">The event store whose outbox the facts are appended to.</param>
/// <param name="Namespace">The namespace of the event store.</param>
/// <param name="OperatorAudience">The audience the facts are addressed to, or empty.</param>
/// <param name="InboxSequence">The sequence the operator's requests arrive in, or empty when they are not read.</param>
/// <param name="TransferHost">The one host a requested file is sent to, or empty when requests are not answered.</param>
public record ReportDestination(string EventStore, string Namespace, string OperatorAudience, string InboxSequence, string TransferHost);
