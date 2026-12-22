// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCueTours } from '@cratis/showrunner.cue.react';
import { useState } from 'react';

const tour = 'order-desk';
const steps = [
    { chapter: 'the-desk', line: 0, text: 'Open the order desk.' },
    { chapter: 'the-desk', line: 1, text: 'Find the newest order.' },
    { chapter: 'the-cards', line: 0, text: 'Open its card to read the details.' }
];

export const ResumeWhereYouStopped = () => {
    const { isLoaded, positionIn, recordPosition, recordFinish } = useCueTours();
    const [stepIndex, setStepIndex] = useState<number>();
    const step = stepIndex === undefined ? undefined : steps[stepIndex];

    const goTo = (index: number) => {
        const next = steps[index];
        setStepIndex(index);
        void recordPosition(tour, next.chapter, next.line);
    };

    const resume = () => {
        const saved = positionIn(tour);
        const index = steps.findIndex(step => step.chapter === saved?.chapter && step.line === saved?.line);
        goTo(index < 0 ? 0 : index);
    };

    const finish = () => {
        void recordFinish(tour);
        setStepIndex(undefined);
    };

    if (step === undefined || stepIndex === undefined) {
        return <button type='button' disabled={!isLoaded} onClick={resume}>Open the tour</button>;
    }

    return (
        <>
            <p>{step.text}</p>
            {stepIndex < steps.length - 1
                ? <button type='button' onClick={() => goTo(stepIndex + 1)}>Next</button>
                : <button type='button' onClick={finish}>Finish</button>}
        </>
    );
};
