// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { QueryResultWithState } from '@cratis/arc/queries';
import { Guid } from '@cratis/fundamentals';
import { MyNote, MyNotes, NoteStatus } from '@cratis/showrunner.notes';
import { act, cleanup, fireEvent, render, RenderResult, waitFor } from '@testing-library/react';
import sinon from 'sinon';
import { NotesButton } from '../../Buttons/NotesButton.js';
import { NotesApplication, stubAvailability } from '../../given/NotesApplication.js';

describe('when a note moves on while my feedback is open', () => {
    const id = Guid.create();
    let result: RenderResult;
    let emit: (response: unknown) => void;

    const emitNote = (status: NoteStatus, statusDetail = '') => act(async () => emit(QueryResultWithState.empty([Object.assign(new MyNote(), {
        id, text: 'Too many clicks', status, statusDetail, target: 0,
        location: { module: 'Orders', feature: '', slice: '' }, screen: { screenId: '', screenName: '', screenPath: '' },
        slices: [], component: '', propertyChanges: [], lastActivityAt: new Date()
    })])));

    beforeEach(async () => {
        stubAvailability(true);
        // The boundary is the query's transport; the hook that observes it stays real.
        sinon.stub(MyNotes.prototype, 'subscribe').callsFake(callback => {
            emit = callback as typeof emit;
            return { unsubscribe: () => undefined } as never;
        });
        result = render(<NotesApplication><NotesButton /></NotesApplication>);
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        fireEvent.click(result.getByRole('menuitem', { name: 'My feedback' }));
        await waitFor(() => result.getByRole('heading', { name: 'My feedback' }));
        await emitNote(NoteStatus.given);
        await waitFor(() => result.getByText('Given'));
    });

    afterEach(() => { cleanup(); sinon.restore(); });

    it('should show an acknowledgement', async () => {
        await emitNote(NoteStatus.acknowledged);
        await waitFor(() => result.getByText('Acknowledged'));
    });

    it('should show a resolution', async () => {
        await emitNote(NoteStatus.addressed, '2.4.0');
        await waitFor(() => result.getByText('Addressed in 2.4.0'));
    });
});
