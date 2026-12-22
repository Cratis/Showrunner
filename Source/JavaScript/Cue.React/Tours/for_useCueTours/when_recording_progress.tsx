// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ByMe, FinishTour, ReportTourPosition } from '@cratis/showrunner.cue';
import { act, cleanup, renderHook } from '@testing-library/react';
import sinon from 'sinon';
import { useCueTours } from '../useCueTours.js';

describe('when recording tour progress', () => {
    const tour = 'order-desk';
    const position = { chapter: 'the-desk', line: 0 };
    const render = () => renderHook(useCueTours);
    let onTheServer: { id: string; started?: boolean; dismissed?: boolean; position?: typeof position }[];
    let reported: { tour: string; chapter: string; line: number }[];
    let finished: string[];
    let sandbox: sinon.SinonSandbox;

    beforeEach(() => {
        onTheServer = [];
        reported = [];
        finished = [];
        sandbox = sinon.createSandbox();
        sandbox.stub(ByMe, 'use').callsFake((() => [{ data: onTheServer, isReady: true }]) as never);
        sandbox.stub(ReportTourPosition.prototype, 'execute').callsFake(function (this: ReportTourPosition) {
            reported.push({ tour: this.tour, chapter: this.chapter, line: this.line });
            return Promise.resolve({ isSuccess: true } as never);
        });
        sandbox.stub(FinishTour.prototype, 'execute').callsFake(function (this: FinishTour) {
            finished.push(this.tour);
            return Promise.resolve({ isSuccess: true } as never);
        });
    });

    afterEach(() => {
        cleanup();
        sandbox.restore();
    });

    describe('and a position is reported twice', () => {
        let hook: ReturnType<typeof render>;

        beforeEach(async () => {
            hook = render();
            const report = () => hook.result.current.recordPosition(tour, position.chapter, position.line);
            await act(report);
            await act(report);
        });

        it('should send the tour, chapter and line once', () => reported.should.deep.equal([{ tour, ...position }]));
        it('should count the tour as started at once', () => hook.result.current.hasStarted(tour).should.be.true);
        it('should wait for the server to report the stored position', () => (hook.result.current.positionIn(tour) === undefined).should.be.true);
    });

    describe('and the tour is finished twice', () => {
        let hook: ReturnType<typeof render>;

        beforeEach(async () => {
            hook = render();
            const finish = () => hook.result.current.recordFinish(tour);
            await act(async () => {
                await Promise.all([finish(), finish()]);
            });
        });

        it('should record the finish once', () => finished.should.deep.equal([tour]));
        it('should count the tour as finished at once', () => hook.result.current.hasFinished(tour).should.be.true);
        it('should count the tour as started at once', () => hook.result.current.hasStarted(tour).should.be.true);
    });

    describe('and the server has only a dismissal', () => {
        beforeEach(() => { onTheServer = [{ id: tour, started: false, dismissed: true }]; });

        it('should know the offer was dismissed', () => render().result.current.hasDismissed(tour).should.be.true);
        it('should not count it as started', () => render().result.current.hasStarted(tour).should.be.false);
    });

    describe('and the server has a position', () => {
        beforeEach(() => { onTheServer = [{ id: tour, started: true, position }]; });

        it('should give the stored position', () => render().result.current.positionIn(tour)!.should.deep.equal(position));
    });
});
