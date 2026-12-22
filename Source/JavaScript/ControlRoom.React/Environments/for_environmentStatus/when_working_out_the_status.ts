// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ControlRoomEnvironmentState } from '@cratis/showrunner.controlroom';
import { defaultControlRoomLabels } from '../../Labels/defaultControlRoomLabels.js';
import { badgeFor, statusOf } from '../environmentStatus.js';

describe('when working out the status', () => {
    it('should be connected for an enrolled environment with an open tunnel', () => statusOf({ state: ControlRoomEnvironmentState.enrolled, connected: true }).should.equal('connected'));
    it('should be offline for an enrolled environment without one', () => statusOf({ state: ControlRoomEnvironmentState.enrolled, connected: false }).should.equal('offline'));
    it('should be pending while the code is not redeemed', () => statusOf({ state: ControlRoomEnvironmentState.pending, connected: false }).should.equal('pending'));
    it('should be revoked even while the tunnel is still open', () => statusOf({ state: ControlRoomEnvironmentState.revoked, connected: true }).should.equal('revoked'));
    it('should show a revoked environment as a danger', () => badgeFor('revoked', defaultControlRoomLabels).severity.should.equal('danger'));
    it('should word the status from the labels', () => badgeFor('connected', defaultControlRoomLabels).label.should.equal('Connected'));
});
