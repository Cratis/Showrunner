// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Meta, StoryObj } from '@storybook/react-vite';
import { aNoteContext } from '../given/aNoteContext.js';
import { NotesHarness } from '../given/NotesHarness.js';
import { knownSlices } from '../given/storyNotes.js';
import { SlicesFeedbackDialog } from './SlicesFeedbackDialog.js';

const meta = {
    title: 'Notes/SlicesFeedbackDialog',
    component: SlicesFeedbackDialog,
    args: { context: aNoteContext() },
    decorators: [Story => <NotesHarness><Story /></NotesHarness>]
} satisfies Meta<typeof SlicesFeedbackDialog>;

export default meta;

type Story = StoryObj<typeof meta>;

/** The slices active on the screen to choose among. */
export const ActiveSlices: Story = {};

/** The user can also search all the slices the host knows. */
export const WithKnownSlices: Story = { args: { knownSlices } };
