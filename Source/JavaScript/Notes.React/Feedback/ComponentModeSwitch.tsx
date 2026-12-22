// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ToggleGroup } from '@cratis/components/Common';
import { RefObject, useEffect, useId } from 'react';
import { useNotesLabels } from '../Provider/NotesContext.js';

/**
 * How feedback on a component is given.
 */
export type ComponentFeedbackMode = 'describe' | 'change';

/**
 * Props for {@link ComponentModeSwitch}.
 */
export interface ComponentModeSwitchProps {
    /** The mode. */
    mode: ComponentFeedbackMode;

    /** Called with the mode the user chooses. */
    onChange: (mode: ComponentFeedbackMode) => void;

    /** Set to true to have the chosen mode take focus when the switch appears; the switch sets it back to false. */
    focusRequest?: RefObject<boolean>;
}

/**
 * Switches between describing a component and changing it.
 */
export const ComponentModeSwitch = ({ mode, onChange, focusRequest }: ComponentModeSwitchProps) => {
    const labels = useNotesLabels();
    const id = useId();

    useEffect(() => {
        if (!focusRequest?.current) {
            return;
        }

        // A dialog that has just opened focuses its title in the next frame, so this waits for the one after.
        let frame = requestAnimationFrame(() => {
            frame = requestAnimationFrame(() => {
                focusRequest.current = false;
                document.querySelector<HTMLElement>(`[data-notes-mode-switch="${id}"] [data-selected]`)?.focus();
            });
        });
        return () => cancelAnimationFrame(frame);
    }, [focusRequest, id]);

    return (
        <ToggleGroup
            aria-label={labels.component.mode}
            pt={{ root: { 'data-notes-mode-switch': id } }}
            value={mode}
            options={[
                { value: 'describe', label: labels.component.describe },
                { value: 'change', label: labels.component.change }
            ]}
            onChange={value => onChange(value as ComponentFeedbackMode)} />
    );
};
