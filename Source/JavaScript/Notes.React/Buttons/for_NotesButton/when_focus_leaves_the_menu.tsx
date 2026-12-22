// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { act, cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import { NotesHarness } from '../../given/NotesHarness.js';
import { NotesButton } from '../NotesButton.js';

describe('when focus leaves the menu', () => {
    let result: RenderResult;

    beforeEach(() => {
        result = render(<NotesHarness><NotesButton /><button type='button'>Elsewhere</button></NotesHarness>);
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
    });

    afterEach(() => cleanup());

    describe('and moves elsewhere on the page', () => {
        beforeEach(() => act(() => result.getByRole('button', { name: 'Elsewhere' }).focus()));

        it('should close the menu', () => (result.queryByRole('menu') === null).should.be.true);
        it('should leave focus where the user put it', () => (document.activeElement === result.getByRole('button', { name: 'Elsewhere' })).should.be.true);
    });

    describe('and nothing receives it', () => {
        beforeEach(() => act(() => (document.activeElement as HTMLElement).blur()));

        it('should keep the menu open', () => (result.queryByRole('menu') !== null).should.be.true);
    });
});
