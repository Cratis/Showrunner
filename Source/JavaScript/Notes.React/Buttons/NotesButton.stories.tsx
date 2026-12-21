// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Meta, StoryObj } from '@storybook/react-vite';
import { userEvent, within } from 'storybook/test';
import { defaultNotesLabels } from '../Labels/index.js';
import { NotesHarness } from '../given/NotesHarness.js';
import { NotesButton } from './NotesButton.js';

const meta = {
    title: 'Notes/NotesButton',
    component: NotesButton,
    decorators: [Story => <NotesHarness><Story /></NotesHarness>]
} satisfies Meta<typeof NotesButton>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Large: Story = { args: { size: 'large' } };

/** The small button is the icon only, with the text as tooltip and accessible name. */
export const Small: Story = { args: { size: 'small' } };

/** The drop-down is open and offers feedback on slices, the screen, a component and the user's own feedback. */
export const DropDownOpen: Story = {
    args: { size: 'large' },
    play: async ({ canvasElement }) => {
        await userEvent.click(within(canvasElement).getByRole('button', { name: defaultNotesLabels.button.moreOptions }));
    }
};
