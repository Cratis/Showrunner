// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import { NotesHarness } from '../../given/NotesHarness.js';
import { NotesButton } from '../NotesButton.js';

describe('when choosing to point at something', () => {
    let result: RenderResult;

    beforeEach(() => {
        result = render(<NotesHarness><NotesButton /></NotesHarness>);
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        fireEvent.click(result.getByRole('menuitem', { name: 'Point at something…' }));
    });

    afterEach(() => cleanup());

    it('should give focus back to the toggle', () => (document.activeElement === result.getByRole('button', { name: 'More ways to give feedback' })).should.be.true);
});
