// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import { NotesHarness } from '../../given/NotesHarness.js';
import { NotesButton } from '../NotesButton.js';

const items = [
    { position: 'the first', name: 'About specific slices…' },
    { position: 'a middle', name: 'About this screen…' },
    { position: 'the last', name: 'My feedback' }
];

const keys = [
    { key: 'Tab', shiftKey: false },
    { key: 'Shift+Tab', shiftKey: true }
];

describe('when tabbing out of the menu', () => {
    let result: RenderResult;
    let toggle: HTMLElement;
    let browserMovesOn: boolean;

    afterEach(() => cleanup());

    keys.forEach(({ key, shiftKey }) => items.forEach(({ position, name }) => {
        describe(`and ${key} is pressed on ${position} item`, () => {
            let tabIndex: number;

            beforeEach(() => {
                result = render(<NotesHarness><NotesButton /></NotesHarness>);
                toggle = result.getByRole('button', { name: 'More ways to give feedback' });
                fireEvent.click(toggle);
                const item = result.getByRole('menuitem', { name });
                item.focus();
                tabIndex = item.tabIndex;
                browserMovesOn = fireEvent.keyDown(item, { key: 'Tab', shiftKey });
            });

            it('should not have the item as a tab stop', () => tabIndex.should.equal(-1));
            it('should close the menu', () => (result.queryByRole('menu') === null).should.be.true);
            it('should move focus to the toggle', () => (document.activeElement === toggle).should.be.true);
            it('should let the browser move on from the toggle', () => browserMovesOn.should.be.true);
        });
    }));
});
