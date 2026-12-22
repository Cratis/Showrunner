// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { GiveNoteOnSlices } from '@cratis/showrunner.notes';
import { cleanup, fireEvent, render, RenderResult, waitFor } from '@testing-library/react';
import sinon from 'sinon';
import { NotesButton } from '../../Buttons/NotesButton.js';
import { NotesApplication, stubAvailability } from '../../given/NotesApplication.js';
import { stubExecute } from '../../given/executing.js';
import { press } from '../../given/pressing.js';

describe('when the user gives feedback on slices', () => {
    let result: RenderResult;
    let execution: ReturnType<typeof stubExecute>;

    beforeEach(async () => {
        stubAvailability(true);
        execution = stubExecute(GiveNoteOnSlices);
        result = render(
            <NotesApplication knownSlices={[{ module: 'Billing', feature: 'Invoices', slice: 'Pay' }]}>
                <NotesButton />
            </NotesApplication>
        );
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        fireEvent.click(result.getByRole('menuitem', { name: 'About specific slices…' }));
        await waitFor(() => result.getByLabelText('Search all slices'));
        fireEvent.change(result.getByLabelText('Search all slices'), { target: { value: 'bill' } });
        fireEvent.click(result.getByRole('checkbox', { name: 'Billing › Invoices › Pay' }));
        fireEvent.change(result.getByLabelText('What do you think?'), { target: { value: 'Too slow' } });
        await press(result, 'Send feedback');
        await waitFor(() => execution.stub.called.should.be.true);
    });

    afterEach(() => { cleanup(); sinon.restore(); });

    it('should send the chosen slice', () => (execution.executions[0].slices as { module: string, feature: string, slice: string }[])
        .map(({ module, feature, slice }) => ({ module, feature, slice }))
        .should.deep.equal([{ module: 'Billing', feature: 'Invoices', slice: 'Pay' }]));
    it('should send the context', () => (execution.executions[0].context as { screen: { screenId: string } }).screen.screenId.should.equal('order-details'));
    it('should send the text', () => execution.executions[0].text!.should.equal('Too slow'));
});
