// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { CheckoutStatus, CurrentCheckout } from '@cratis/showrunner.boxoffice';
import { expect } from 'chai';
import { checkoutOutcome } from '../checkouts.js';

const started = Guid.parse('c0000000-0000-4000-8000-000000000001');
const another = Guid.parse('c0000000-0000-4000-8000-000000000002');

const attempt = (checkout: Guid, status: CheckoutStatus, url = '', reason = ''): CurrentCheckout =>
    Object.assign(new CurrentCheckout(), { id: 'tenant', checkout, status, url, reason });

describe('when deciding what to do about an attempt to buy', () => {
    it('should wait when nothing was started', () => {
        expect(checkoutOutcome(undefined, attempt(started, CheckoutStatus.open, 'https://pay.example/1')).kind).to.equal('waiting');
    });

    it('should wait while the operator has not answered', () => {
        expect(checkoutOutcome(started, attempt(started, CheckoutStatus.waiting)).kind).to.equal('waiting');
    });

    it('should send the customer to pay when the checkout is open', () => {
        expect(checkoutOutcome(started, attempt(started, CheckoutStatus.open, 'https://pay.example/1'))).to.deep.equal({ kind: 'pay', url: 'https://pay.example/1' });
    });

    it('should say why when the operator refused', () => {
        expect(checkoutOutcome(started, attempt(started, CheckoutStatus.refused, '', 'Not sold'))).to.deep.equal({ kind: 'refused', reason: 'Not sold' });
    });

    it('should ignore the answer to another attempt', () => {
        expect(checkoutOutcome(started, attempt(another, CheckoutStatus.open, 'https://pay.example/2')).kind).to.equal('waiting');
    });
});
