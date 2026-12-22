// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { describeComponentElement } from '@cratis/components/ComponentPicker';
import { Button } from '@cratis/components/Common';
import { cleanup, fireEvent, render, RenderResult, waitFor } from '@testing-library/react';
import { aNoteContext } from '../../given/aNoteContext.js';
import { NotesHarness } from '../../given/NotesHarness.js';
import { ComponentFeedbackDialog } from '../ComponentFeedbackDialog.js';

describe('when switching between describing and changing a component', () => {
    let dialog: RenderResult;

    const choose = async (name: string) => {
        fireEvent.click(dialog.getByRole('radio', { name }));
        await waitFor(() => (document.activeElement === dialog.getByRole('radio', { name })).should.be.true);
    };

    beforeEach(() => {
        const page = render(<NotesHarness><Button id='save' label='Save' /></NotesHarness>);
        const picked = describeComponentElement(page.container.querySelector('[data-cratis-component="Button"]')!, null);
        dialog = render(<NotesHarness><ComponentFeedbackDialog context={aNoteContext()} picked={picked} /></NotesHarness>);
    });

    afterEach(() => cleanup());

    it('should keep focus on the switch when changing', () => choose('Change it'));

    it('should keep focus on the switch when going back to describing', async () => {
        await choose('Change it');
        await choose('Describe it');
    });
});
