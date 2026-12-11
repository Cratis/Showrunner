// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { BillingInterval, CheckoutStatus, CurrentCheckout, PortalIntent } from '@cratis/showrunner.boxoffice';
import { cleanup, fireEvent, render, waitFor } from '@testing-library/react';
import { expect } from 'chai';
import sinon from 'sinon';
import { BoxOfficeHarness } from '../../given/BoxOfficeHarness.js';
import { PortalButton } from '../../Portal/PortalButton.js';

const offer = Guid.parse('5c1a0003-0000-4000-8000-000000000003');
const started = Guid.parse('c0000000-0000-4000-8000-000000000001');

const open = Object.assign(new CurrentCheckout(), { id: 'tenant', checkout: started, status: CheckoutStatus.open, url: 'https://pay.example/1', reason: '' });

const renderBuy = (startCheckout: sinon.SinonStub, goToCheckout: sinon.SinonStub, latestCheckout?: CurrentCheckout) => render(
    <BoxOfficeHarness startCheckout={startCheckout} goToCheckout={goToCheckout} latestCheckout={latestCheckout}>
        <PortalButton intent={PortalIntent.buy} offer={offer} label='Buy' />
    </BoxOfficeHarness>
);

describe('when buying an offer', () => {
    afterEach(() => cleanup());

    describe('and the operator opens a checkout', () => {
        it('should start the attempt monthly and send the customer to pay', async () => {
            const startCheckout = sinon.stub().resolves(started);
            const goToCheckout = sinon.stub();
            const result = renderBuy(startCheckout, goToCheckout, open);
            fireEvent.click(result.getByRole('button', { name: 'Buy' }));
            await waitFor(() => goToCheckout.calledOnceWith('https://pay.example/1').should.be.true);
            expect(startCheckout.calledOnceWith(offer, BillingInterval.monthly)).to.equal(true);
        });
    });

    describe('and the attempt cannot be started', () => {
        it('should not send the customer anywhere', async () => {
            const startCheckout = sinon.stub().resolves(undefined);
            const goToCheckout = sinon.stub();
            const result = renderBuy(startCheckout, goToCheckout, open);
            fireEvent.click(result.getByRole('button', { name: 'Buy' }));
            await waitFor(() => startCheckout.calledOnce.should.be.true);
            expect(goToCheckout.called).to.equal(false);
        });
    });
});
