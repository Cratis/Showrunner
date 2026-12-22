// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, RenderResult } from '@testing-library/react';
import { useState } from 'react';
import { LocationParts } from '../../Context/formatLocation.js';
import { NotesHarness } from '../../given/NotesHarness.js';
import { SliceChooser } from '../SliceChooser.js';

const active = [{ module: 'Orders', feature: 'Editing', slice: 'Change order' }];
const Chooser = () => {
    const [chosen, setChosen] = useState<LocationParts[]>([]);
    return <SliceChooser active={active} known={[]} chosen={chosen} onChange={setChosen} />;
};

describe('when adding and removing a slice', () => {
    let result: RenderResult;

    beforeEach(() => {
        result = render(<NotesHarness><Chooser /></NotesHarness>);
        fireEvent.click(result.getByRole('checkbox', { name: 'Orders › Editing › Change order' }));
    });

    afterEach(() => cleanup());

    it('should announce the addition', () => result.getByRole('status').textContent!.should.equal('Added Orders › Editing › Change order'));

    it('should announce the removal', () => {
        fireEvent.click(result.getByRole('button', { name: 'Remove Orders › Editing › Change order' }));
        result.getByRole('status').textContent!.should.equal('Removed Orders › Editing › Change order');
    });
});
