// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { QueryResultWithState } from '@cratis/arc/queries';
import { MyNotes } from '@cratis/showrunner.notes';
import { act, cleanup, render } from '@testing-library/react';
import sinon from 'sinon';
import { NotesApplication, stubAvailability } from '../../given/NotesApplication.js';
import { Notes, useNotes } from '../NotesContext.js';

const openers = ['giveFeedback', 'giveFeedbackOnSlices', 'giveFeedbackOnScreen', 'pointAtSomething', 'showMyFeedback'] as const;

describe('when dialogs are opened from code without notes being available', () => {
    let notes: Notes;

    const Caller = () => {
        notes = useNotes();
        return null;
    };

    afterEach(() => { cleanup(); sinon.restore(); });

    const callers = [
        { state: 'notes is off or the user is not allowed', isEnabled: false, signedIn: true },
        { state: 'the user is not signed in', isEnabled: true, signedIn: false }
    ];

    for (const { state, isEnabled, signedIn } of callers) {
        describe(`and ${state}`, () => {
            for (const opener of openers) {
                it(`should open nothing from ${opener}`, async () => {
                    stubAvailability(isEnabled);
                    sinon.stub(MyNotes, 'use').returns([QueryResultWithState.empty([]), (() => undefined) as never]);
                    render(<NotesApplication signedIn={signedIn}><Caller /></NotesApplication>);
                    await act(async () => notes[opener]());
                    (document.querySelector('[role="dialog"], [data-cratis-kind="picker"]') === null).should.equal(true);
                });
            }
        });
    }
});
