// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.ProtectedValues;

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Sent by an operator to set the mail server the emails of a product leave through, so the operator can configure it for a
/// product without the product's deployment changing. It overrides the server in the product's configuration until it is
/// replaced.
/// </summary>
/// <remarks>
/// The password is a secret. It is protected under the compliance subject of the event and crosses a federation link only when
/// the operator has let this event type carry protected values; the product stores it protected again and uses it only to sign
/// in to the mail server. It is never logged, shown in an error or put in an event that is not protected.
/// </remarks>
/// <param name="Environment">The environment the server is for.</param>
/// <param name="Host">The mail server.</param>
/// <param name="Port">The port.</param>
/// <param name="Security">How the connection is secured: <c>None</c>, <c>StartTls</c> or <c>Tls</c>.</param>
/// <param name="UserName">The user name; empty for a server that does not ask who is sending.</param>
/// <param name="Password">The password; empty for none.</param>
/// <param name="RequestId">The id of the request, which a refusal names.</param>
[EventType]
[Public]
[Audience]
public record EmailServerSet(
    string Environment,
    string Host,
    int Port,
    string Security,
    string UserName,
    [property: Encrypted(EncryptionScope.Namespace)] string Password,
    string RequestId);
