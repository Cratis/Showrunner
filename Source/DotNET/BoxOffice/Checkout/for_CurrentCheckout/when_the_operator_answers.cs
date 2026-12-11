// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.BoxOffice.Contracts.Checkout;
using Cratis.Showrunner.BoxOffice.Contracts.Offers;
using Cratis.Showrunner.BoxOffice.Receiving;

namespace Cratis.Showrunner.BoxOffice.Checkout.for_CurrentCheckout;

public class when_the_operator_answers : Specification
{
    static readonly CheckoutId _first = Guid.NewGuid();
    static readonly CheckoutId _second = Guid.NewGuid();
    CurrentCheckout _afterStart;
    CurrentCheckout _opened;
    CurrentCheckout _answerToTheReplacedAttempt;
    CurrentCheckout _refused;

    void Because()
    {
        var context = EventContext.Empty with { EventSourceId = TenantStream.Id };
        var buyer = new Person("github", "42", PersonName.NotSet, Email.NotSet);
        _afterStart = CurrentCheckout.Reduce(new CheckoutStarted(_first, Guid.NewGuid(), BillingInterval.Monthly, "/billing", buyer), null, context);
        _opened = CurrentCheckout.Reduce(new OperatorOpenedCheckout(_first, "https://pay.example/1"), _afterStart);
        var replaced = CurrentCheckout.Reduce(new CheckoutStarted(_second, Guid.NewGuid(), BillingInterval.Yearly, "/billing", buyer), _opened, context);
        _answerToTheReplacedAttempt = CurrentCheckout.Reduce(new OperatorOpenedCheckout(_first, "https://pay.example/old"), replaced);
        _refused = CurrentCheckout.Reduce(new OperatorRefusedCheckout(_second, "Not sold"), replaced);
    }

    [Fact] void should_wait_after_the_start() => _afterStart.Status.ShouldEqual(CheckoutStatus.Waiting);
    [Fact] void should_open_with_the_address() => (_opened.Status, (string)_opened.Url).ShouldEqual((CheckoutStatus.Open, "https://pay.example/1"));
    [Fact] void should_ignore_an_answer_to_a_replaced_attempt() => (_answerToTheReplacedAttempt.Checkout, _answerToTheReplacedAttempt.Status).ShouldEqual((_second, CheckoutStatus.Waiting));
    [Fact] void should_carry_the_refusal() => (_refused.Status, (string)_refused.Reason).ShouldEqual((CheckoutStatus.Refused, "Not sold"));
}
#endif
