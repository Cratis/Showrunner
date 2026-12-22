// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CommandResult } from '@cratis/arc/commands';
import { Button } from '@cratis/components/Common';
import { SuggestComponentPropertyChange } from '@cratis/showrunner.notes';
import { cleanup, fireEvent, render, RenderResult, waitFor } from '@testing-library/react';
import sinon from 'sinon';
import { NotesButton } from '../../Buttons/NotesButton.js';
import { NotesApplication, stubAvailability } from '../../given/NotesApplication.js';
import { stubExecute } from '../../given/executing.js';
import { press } from '../../given/pressing.js';

interface Sent {
    property: string;
    currentValue: string;
    suggestedValue: string;
    context: { screen: { screenId: string } };
    component: { componentName: string, componentId: string };
}

describe('when the user changes a component', () => {
    let result: RenderResult;
    let execution: ReturnType<typeof stubExecute>;
    let sent: Sent[];
    let release: () => void;

    const component = () => result.container.querySelector('[data-cratis-slice="Change order"] [data-cratis-component="Button"]')!;
    const presented = () => ({ variant: component().getAttribute('data-variant'), label: component().textContent });
    const isHighlighted = () => document.querySelector('[data-cratis-kind="highlight"]') !== null;
    const dialogIsClosed = () => waitFor(() => (document.querySelector('[role="dialog"]') === null).should.be.true);

    beforeEach(async () => {
        stubAvailability(true);
        sent = [];
        const gate = new Promise<CommandResult>(resolve => { release = () => resolve(CommandResult.empty); });
        execution = stubExecute(SuggestComponentPropertyChange);
        // Every execution runs on the same command instance, so keep what it held at the time.
        execution.stub.callsFake(function (this: Sent) {
            sent.push({ property: this.property, currentValue: this.currentValue, suggestedValue: this.suggestedValue, context: this.context, component: this.component });
            return gate;
        });
        result = render(
            <NotesApplication>
                <NotesButton />
                <div data-cratis-module='Orders' data-cratis-feature='Editing' data-cratis-slice='Change order' style={{ display: 'contents' }}>
                    <Button id='save-order' variant='solid' label='Save order' />
                </div>
            </NotesApplication>
        );
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        fireEvent.click(result.getByRole('menuitem', { name: 'Point at something…' }));
        await waitFor(() => (document.querySelector('[data-cratis-kind="picker"]') !== null).should.be.true);
        fireEvent.click(result.getByRole('button', { name: 'Save order' }));
        await waitFor(() => result.getByRole('radio', { name: 'Change it' }));
        fireEvent.click(result.getByRole('radio', { name: 'Change it' }));
        await waitFor(() => result.getByLabelText('Variant'));
        fireEvent.change(result.getByLabelText('Label'), { target: { value: 'Store order' } });
        fireEvent.change(result.getByLabelText('Variant'), { target: { value: 'outline' } });
        await waitFor(() => presented().should.deep.equal({ variant: 'outline', label: 'Store order' }));
    });

    afterEach(() => { release(); cleanup(); sinon.restore(); });

    it('should keep the component highlighted while the dialog is open', () => waitFor(() => isHighlighted().should.be.true));

    describe('and sends the changes, pressing twice', () => {
        beforeEach(async () => {
            await press(result, 'Send changes', 2);
            release();
            await dialogIsClosed();
        });

        it('should send one suggestion per changed property', () => sent.map(({ property, currentValue, suggestedValue }) => ({ property, currentValue, suggestedValue })).should.deep.equal([
            { property: 'label', currentValue: 'Save order', suggestedValue: 'Store order' },
            { property: 'variant', currentValue: 'solid', suggestedValue: 'outline' }
        ]));
        it('should send the context with each', () => sent.map(command => command.context.screen.screenId).should.deep.equal(['order-details', 'order-details']));
        it('should send the picked component with each', () => sent.map(command => `${command.component.componentName} ${command.component.componentId}`).should.deep.equal(['Button save-order', 'Button save-order']));
        it('should remove the highlight', () => isHighlighted().should.be.false);
        it('should restore the component', () => presented().should.deep.equal({ variant: 'solid', label: 'Save order' }));
    });

    describe('and cancels', () => {
        beforeEach(async () => {
            fireEvent.click(result.getByRole('button', { name: 'Cancel' }));
            await dialogIsClosed();
        });

        it('should send nothing', () => sent.length.should.equal(0));
        it('should remove the highlight', () => isHighlighted().should.be.false);
        it('should restore the component', () => presented().should.deep.equal({ variant: 'solid', label: 'Save order' }));
    });
});
