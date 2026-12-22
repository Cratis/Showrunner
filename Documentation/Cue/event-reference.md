---
title: Event reference
description: The four events Cue records for guided tours, the properties each event carries and how Cue groups them by person in Chronicle for reading and erasure.
---

Cue appends four events to record what a person has done with a guided tour.

## TourStarted

A person started a guided tour. Only the first start of a tour is a fact: starting it again records nothing.

| Property | Meaning |
| --- | --- |
| `Tour` | The name of the tour, as the application knows it. Renaming a tour makes every person look as if they never started it. |
| `Viewer` | The person, by the subject the application knows them by. Personal data. |

The event is appended under an event source derived from the person's subject, `cue-viewer-` followed by a SHA-256 hash of the subject, so the subject itself is not stored in the event source id. The compliance subject is the same value, so erasing the person erases what Cue holds about them.

## TourPositionReached

A person reached a line in a chapter. Each new position replaces the previous position in the read model. For an unstarted tour, `TourStarted` comes first.

| Property | Meaning |
| --- | --- |
| `Tour` | The name of the tour. |
| `Chapter` | The stable name of the chapter within the tour. |
| `Line` | The zero-based line within the chapter. |

## TourFinished

A person finished a tour. A tour counts as finished once: finishing it again records nothing, and two machines finishing at the same moment still show one finish. For an unstarted tour, `TourStarted` comes first. Recording a position later does not clear the finish.

| Property | Meaning |
| --- | --- |
| `Tour` | The name of the tour. |

## TourDismissed

A person dismissed the offer to start a tour. A dismissal counts once: dismissing again records nothing. A dismissal does not start the tour.

| Property | Meaning |
| --- | --- |
| `Tour` | The name of the tour. |

The position, finish and dismissal events use the same event source and compliance subject as `TourStarted`. They carry no personal data in the payload.

## Upgrading Cue

From this version on, Cue records at most one `TourStarted`, one `TourFinished`, and one `TourDismissed` per person and tour. When two requests try to record the same milestone, both succeed and only one records that event. Earlier events without keys still count. Existing duplicates remain, and an older Cue version running alongside this one during an upgrade can still add duplicates.

The event store server must run Chronicle 19.91.0 or later, which supports keyed appends. Cue does not fall back to unkeyed writes. If Chronicle reports that a keyed event was already appended before erasure, Cue treats that outcome as success without writing the event again.

Cue saves these events immediately, including positions. If an application runs a Cue command inside another command that later fails, the Cue events are not rolled back. An outer command with read protection `On` refuses these immediate appends.

If you call `StartTour.Handle`, `FinishTour.Handle`, `DismissTour.Handle`, or `ReportTourPosition.Handle` directly, this is a breaking change: pass an `IEventLog` and the executing `CommandContext` after the existing decision parameter. Each method now returns `Task` instead of `IEnumerable<EventForEventSourceId>`. Await the task; the handler writes the events itself.

## Reading it

`StartedTours` is the person's history: one read model per person, with the tours in the order they first started them. It is built from `TourStarted` and nothing else, and counts a tour once however often it was started.

`ViewerProgress` reads all four events. It gives the last recorded position and whether the person started or finished each tour or dismissed its offer. `StartedTour.ByMe` observes this model for the signed-in person.

## Changing it

Each event has one generation. A change to an event’s shape is a new event type beside it, not a change to the existing type, so that the history already recorded keeps meaning what it meant.
