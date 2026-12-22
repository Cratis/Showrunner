---
title: Remember who has taken a tour
description: Record a signed-in person’s guided-tour progress with Cue, resume a tour where they stopped on another device, and remember when they finish or dismiss it.
---

A button that points at a tour should stop pointing once the person starts it or dismisses the offer, on every device they use. `Cratis.Showrunner.Cue` records what the person has done with their tours. The backend does not play tours and holds no script.

## What is recorded

`StartTour` is the command the application calls when a person starts a tour. It appends `TourStarted` under the person's own event source, once. Starting the same tour again appends nothing, so how often a person watches a tour changes nothing about whether they have seen it. Someone who is not signed in has nothing to remember, and the command is refused.

`StartedTour.ByMe` is an observable query that gives the signed-in person's tour history as it changes. The frontend reads it through `useCueTours` and `useTourNudge`, so when a person starts a tour or dismisses its offer on one device, the pointer goes away on the others without a reload. `hasStarted` answers from the person's own history and from what they started on this device a moment ago, since a query follows the event log and may not have caught up yet.

## Continue where the person stopped

If your application plays the tour itself, report what the person does with these commands:

- `ReportTourPosition` records the last chapter and zero-based line reached. The first report starts the tour if needed, and repeating the same position records nothing. Reporting a position after finishing lets the person resume a rewatch without undoing the finish.
- `FinishTour` records the first finish, starting the tour first if needed. A second finish records nothing.
- `DismissTour` records that the person closed the start-here offer. It records only the first dismissal and does not start the tour.

`StartedTour.ByMe` gives each tour's `started`, `finished`, `dismissed` and `position` fields alongside its `id`. A dismissed offer can have `dismissed: true` and `started: false`. The `position`, when present, contains `chapter` and `line`.

From `useCueTours`, use `positionIn` to read the last position received from the server, `recordPosition` as your player moves and `recordFinish` when the tour ends. `hasFinished` and `hasDismissed` also count what the person has just recorded on this device. Use `recordDismissal(tour)` when they close the offer. If you use `useTourNudge`, its `recordDismissal()` hides the pointer immediately and records the dismissal for that tour.

This player waits for the history before opening the tour and uses its own steps after that. If the saved position is missing or no longer in the script, it starts at the first step.

```tsx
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
```

Progress is isolated by person using an event source that the server derives from the signed-in subject, never from the client, and by organization when the host selects a separate event store namespace for each organization.

## Configure the tours

`AddCue` takes `CueOptions`:

```csharp
builder.AddCue(cue => cue.Tours = ["order-desk", "month-end"]);
```

`Tours` lists the tour names the application accepts. A name that is not on the list, or is empty, is refused with a validation message. Left empty, any name is accepted, which leaves the application nothing to guard against a client that invents tours.

## Who is signed in

Cue tells people apart by the `sub` claim of the current principal, or the name identifier when there is none. An application that identifies people by something else registers its own `ISignedInViewer` before `AddCue`:

```csharp
builder.Services.AddTransient<ISignedInViewer, MyViewer>();
```

`ISignedInViewer` says whether someone is signed in and gives their `ViewerSubject`. Whatever it returns identifies a person in the application's own terms, so it should be stable.

## Personal data

The history is recorded under an event source derived from the person's subject by a one-way hash, so the subject itself never becomes an identifier that is stored in the clear. `TourStarted` carries the subject marked as personal data; the position, finish and dismissal events do not carry it. All four events use the person as the compliance subject, so an erasure request for that person finds what Cue recorded about them and erases it. See the [event reference](./event-reference.md).

## Read the history from the backend

An application that wants to know on the server which tours a person started, such as to carry it on the identity it publishes, asks `IViewerTours`:

```csharp
var started = await tours.Of(subject);
var hasStarted = started.Has("order-desk");
```

To read the position, finish and dismissal too, ask `IViewerTourProgress` for the person's history. The returned `ViewerProgress` has a `For(tour)` method that gives the progress for one tour, or nothing if it has no history.
