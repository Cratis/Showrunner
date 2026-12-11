// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Checkout;

/// <summary>
/// The exception that is thrown when a checkout is started and the signed-in user can not be told from their claims. A command
/// that needs a signed-in user is refused before it gets here, so this is a host that signs users in without a subject.
/// </summary>
public class CheckoutBuyerNotKnown()
    : Exception("The signed-in user has no subject, so the operator can not be told who is buying.");
