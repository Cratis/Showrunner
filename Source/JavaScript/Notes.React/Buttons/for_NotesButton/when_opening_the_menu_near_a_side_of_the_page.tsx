// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import sinon from 'sinon';
import { NotesHarness } from '../../given/NotesHarness.js';
import { NotesButton } from '../NotesButton.js';

// jsdom has no layout, so where the menu would be and how wide the page is are stubbed.
const placements = [
    { where: 'would fall outside the left side', left: -100, right: 124, align: 'start' },
    { where: 'would fall outside the right side', left: 900, right: 1124, align: 'start' },
    { where: 'fits on the page', left: 400, right: 624, align: undefined }
];

describe('when opening the menu near a side of the page', () => {
    afterEach(() => {
        cleanup();
        sinon.restore();
    });

    placements.forEach(({ where, left, right, align }) => {
        describe(`and it ${where}`, () => {
            let result: RenderResult;

            beforeEach(() => {
                sinon.stub(Element.prototype, 'getBoundingClientRect').returns({ left, right } as DOMRect);
                sinon.stub(Element.prototype, 'clientWidth').get(() => 1024);
                result = render(<NotesHarness><NotesButton /></NotesHarness>);
                fireEvent.click(result.getByRole('button', { name: 'More ways to give feedback' }));
            });

            it('should line the menu up with the side that keeps it visible', () => (result.getByRole('menu').dataset.align === align).should.be.true);
        });
    });
});
