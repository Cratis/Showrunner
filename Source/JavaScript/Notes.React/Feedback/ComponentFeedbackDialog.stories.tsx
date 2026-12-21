// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { describeComponentElement, PickedComponent } from '@cratis/components/ComponentPicker';
import type { Meta, StoryObj } from '@storybook/react-vite';
import { useEffect, useRef, useState } from 'react';
import { aNoteContext } from '../given/aNoteContext.js';
import { NotesHarness } from '../given/NotesHarness.js';
import { ComponentFeedbackDialog, ComponentFeedbackDialogProps } from './ComponentFeedbackDialog.js';

/** Renders a button, picks it once it is on the page, and gives feedback on it. */
const OnPickedButton = (props: Omit<ComponentFeedbackDialogProps, 'picked'>) => {
    const host = useRef<HTMLDivElement>(null);
    const [picked, setPicked] = useState<PickedComponent>();

    useEffect(() => {
        const element = host.current?.querySelector('[data-cratis-component="Button"]');
        if (element) {
            setPicked(describeComponentElement(element, null, () => ({ slice: { module: 'Orders', feature: 'Editing', slice: 'Change order' } })));
        }
    }, []);

    return (
        <>
            <div ref={host}><Button id='save' variant='solid' label='Save' /></div>
            {picked && <ComponentFeedbackDialog {...props} picked={picked} />}
        </>
    );
};

const meta = {
    title: 'Notes/ComponentFeedbackDialog',
    component: OnPickedButton,
    args: { context: aNoteContext() },
    decorators: [Story => <NotesHarness><Story /></NotesHarness>]
} satisfies Meta<typeof OnPickedButton>;

export default meta;

type Story = StoryObj<typeof meta>;

/** The user describes the component they picked. */
export const Describe: Story = { args: { initialMode: 'describe' } };

/** The user changes the component's properties, previewed live. */
export const Change: Story = { args: { initialMode: 'change' } };
