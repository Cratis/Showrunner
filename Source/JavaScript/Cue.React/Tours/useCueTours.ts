// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ByMe, DismissTour, FinishTour, ReportTourPosition, StartTour, StartedTour, TourPosition } from '@cratis/showrunner.cue';
import { useCallback, useMemo, useRef } from 'react';
import { useRememberedTours } from './useRememberedTours.js';

/**
 * What {@link useCueTours} gives a component.
 */
export interface CueTours {
    /**
     * Whether the signed-in person's tour history has arrived. Until it has, {@link hasStarted} knows nothing, so a
     * surface that points at a tour should wait: pointing and then taking the pointer away again is worse than a
     * beat of nothing.
     */
    isLoaded: boolean;

    /**
     * Gets whether the person has started a tour, on this device or any other.
     * @param tour The name of the tour.
     * @returns True when they have; false when they have not, or when it has not arrived yet.
     */
    hasStarted(tour: string): boolean;

    /** Whether the person finished the tour on this device or any other. */
    hasFinished(tour: string): boolean;

    /** Whether the person dismissed the offer on this device or any other. */
    hasDismissed(tour: string): boolean;

    /** The last position received from the server, if one has been recorded. */
    positionIn(tour: string): TourPosition | undefined;

    /**
     * Records that the person started a tour. It counts at once on this device and is recorded for every other; starting
     * a tour again changes nothing.
     * @param tour The name of the tour.
     * @returns Resolves when it has been recorded.
     */
    recordStart(tour: string): Promise<void>;

    /**
     * Records where the person reached and counts the tour as started on this device at once.
     * @param tour The name of the tour.
     * @param chapter The name of the chapter.
     * @param line The zero-based line within the chapter.
     */
    recordPosition(tour: string, chapter: string, line: number): Promise<void>;

    /** Records the first finish and counts the tour as started and finished on this device at once. */
    recordFinish(tour: string): Promise<void>;

    /** Records that the person closed the start-here offer, without starting the tour. */
    recordDismissal(tour: string): Promise<void>;
}

const startedOnServer = (entry: StartedTour | undefined): boolean => entry !== undefined && entry.started !== false;

const startTour = () => new StartTour();
const finishTour = () => new FinishTour();
const dismissTour = () => new DismissTour();

const useRecordOnce = (
    createCommand: () => StartTour | FinishTour | DismissTour,
    hasRecorded: (tour: string) => boolean,
    remember: (tour: string) => boolean
) => useCallback(async (tour: string) => {
    if (hasRecorded(tour) || !remember(tour)) {
        return;
    }

    const command = createCommand();
    command.tour = tour;
    await command.execute();
}, [createCommand, hasRecorded, remember]);

const useReportPosition = (rememberStart: (tour: string) => boolean) => {
    const lastReported = useRef(new Map<string, TourPosition>());
    return useCallback(async (tour: string, chapter: string, line: number) => {
        const previous = lastReported.current.get(tour);
        if (previous?.chapter === chapter && previous.line === line) {
            return;
        }

        lastReported.current.set(tour, { chapter, line });
        rememberStart(tour);
        const command = new ReportTourPosition();
        command.tour = tour;
        command.chapter = chapter;
        command.line = line;
        await command.execute();
    }, [rememberStart]);
};

/**
 * Reads and records the signed-in person's guided-tour progress. Must be used inside Arc's
 * context, like every generated query.
 * @returns The {@link CueTours}.
 */
export const useCueTours = (): CueTours => {
    const [result] = ByMe.use();
    const [started, rememberStart] = useRememberedTours();
    const [finished, rememberFinish] = useRememberedTours();
    const [dismissed, rememberDismissal] = useRememberedTours();
    const server = useMemo(() => new Map((result.data ?? []).map(tour => [tour.id, tour])), [result.data]);

    const hasStarted = useCallback((tour: string) =>
        started.has(tour) || finished.has(tour) || startedOnServer(server.get(tour)), [server, started, finished]);
    const hasFinished = useCallback((tour: string) => finished.has(tour) || server.get(tour)?.finished === true, [server, finished]);
    const hasDismissed = useCallback((tour: string) => dismissed.has(tour) || server.get(tour)?.dismissed === true, [server, dismissed]);
    const positionIn = useCallback((tour: string) => server.get(tour)?.position ?? undefined, [server]);

    const recordStart = useRecordOnce(startTour, hasStarted, rememberStart);
    const recordPosition = useReportPosition(rememberStart);
    const recordFinish = useRecordOnce(finishTour, hasFinished, rememberFinish);
    const recordDismissal = useRecordOnce(dismissTour, hasDismissed, rememberDismissal);

    return { isLoaded: result.isReady, hasStarted, hasFinished, hasDismissed, positionIn, recordStart, recordPosition, recordFinish, recordDismissal };
};
