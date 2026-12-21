// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Meta, StoryObj } from '@storybook/react-vite';
import { aNoteContext } from '../given/aNoteContext.js';
import { NotesHarness } from '../given/NotesHarness.js';
import { FeedbackDialog } from './FeedbackDialog.js';

const meta = {
    title: 'Notes/FeedbackDialog',
    component: FeedbackDialog,
    args: { context: aNoteContext() },
    decorators: [Story => <NotesHarness><Story /></NotesHarness>]
} satisfies Meta<typeof FeedbackDialog>;

export default meta;

type Story = StoryObj<typeof meta>;

/** Feedback on what the user was looking at. */
export const AboutWhatWasOnScreen: Story = { args: { about: 'context' } };

/** Feedback on the screen as a whole. */
export const AboutTheScreen: Story = { args: { about: 'screen' } };
