// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import { NotesHarness } from '../../given/NotesHarness.js';
import { NotesButton } from '../NotesButton.js';

describe('when moving past a switched off item', () => {
    let result: RenderResult;

    const press = (key: string) => fireEvent.keyDown(result.getByRole('menu'), { key });

    beforeEach(() => {
        result = render(<NotesHarness notes={{ isPicking: true }}><NotesButton /></NotesHarness>);
        fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
        press('ArrowDown');
        press('ArrowDown');
    });

    afterEach(() => cleanup());

    it('should reach the item after it going down', () => document.activeElement!.textContent!.should.equal('My feedback'));

    it('should reach the item before it going up', () => {
        press('ArrowUp');
        document.activeElement!.textContent!.should.equal('About this screen…');
    });
});
