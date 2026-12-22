// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Meta, StoryObj } from '@storybook/react-vite';
import { defaultNotesLabels } from '../Labels/index.js';
import { myNotes } from '../given/storyNotes.js';
import { MyFeedbackList } from './MyFeedbackList.js';

const meta = {
    title: 'Notes/MyFeedbackList',
    component: MyFeedbackList,
    args: { labels: defaultNotesLabels, onWithdraw: () => { /* a story withdraws nothing */ } }
} satisfies Meta<typeof MyFeedbackList>;

export default meta;

type Story = StoryObj<typeof meta>;

/** Notes in every state, the most recent first; only those that can be withdrawn have the button. */
export const EveryStatus: Story = { args: { notes: myNotes } };

export const Empty: Story = { args: { notes: [] } };

/** A note is being withdrawn: its button is busy. */
export const Withdrawing: Story = { args: { notes: myNotes, withdrawing: new Set([myNotes[0].id.toString()]) } };
