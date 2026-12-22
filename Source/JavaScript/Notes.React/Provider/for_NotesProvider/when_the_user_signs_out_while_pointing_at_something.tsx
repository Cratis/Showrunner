// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { act, cleanup, fireEvent, render, RenderResult, waitFor } from '@testing-library/react';
import sinon from 'sinon';
import { NotesButton } from '../../Buttons/NotesButton.js';
import { NotesApplication, stubAvailability } from '../../given/NotesApplication.js';

describe('when the user signs out while pointing at something', () => {
    let result: RenderResult;
    let saved: sinon.SinonStub;

    beforeEach(async () => {
        stubAvailability(true);
        saved = sinon.stub();
        const application = (signedIn: boolean) => (
            <NotesApplication signedIn={signedIn}>
                <NotesButton />
                <Button id='save-order' label='Save order' onClick={saved} />
            </NotesApplication>
        );
        result = render(application(true));
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        fireEvent.click(result.getByRole('menuitem', { name: 'Point at something…' }));
        await waitFor(() => result.getByRole('button', { name: 'More ways to give feedback' }).getAttribute('aria-expanded')!.should.equal('false'));
        result.rerender(application(false));
        await act(async () => { fireEvent.click(result.getByRole('button', { name: 'Save order' })); });
    });

    afterEach(() => { cleanup(); sinon.restore(); });

    it('should not ask for feedback on the component', () => (result.queryByRole('heading', { name: 'Give feedback on a component' }) === null).should.equal(true));
    it('should let the click reach the component', () => saved.calledOnce.should.equal(true));
});
