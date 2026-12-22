// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ControlRoomEnvironment, ControlRoomEnvironmentState } from '@cratis/showrunner.controlroom';
import { ControlRoomLabels } from '../Labels/ControlRoomLabels.js';

/**
 * What an environment is, for a person looking at the list.
 */
export type EnvironmentStatus = 'connected' | 'offline' | 'pending' | 'revoked';

/**
 * The severity a status is shown with.
 */
export type StatusSeverity = 'success' | 'warn' | 'info' | 'danger';

/**
 * Works out what an environment is. Being connected only counts for an enrolled one: a revoked environment is revoked whatever its tunnel does.
 * @param environment The environment.
 * @returns Its status.
 */
export const statusOf = (environment: Pick<ControlRoomEnvironment, 'state' | 'connected'>): EnvironmentStatus => {
    switch (environment.state) {
        case ControlRoomEnvironmentState.revoked:
            return 'revoked';
        case ControlRoomEnvironmentState.pending:
            return 'pending';
        default:
            return environment.connected ? 'connected' : 'offline';
    }
};

const severities: Record<EnvironmentStatus, StatusSeverity> = {
    connected: 'success',
    offline: 'warn',
    pending: 'info',
    revoked: 'danger'
};

/**
 * Gets how a status is worded and coloured.
 * @param status The status.
 * @param labels The texts.
 * @returns The text and the severity.
 */
export const badgeFor = (status: EnvironmentStatus, labels: ControlRoomLabels): { label: string; severity: StatusSeverity } =>
    ({ label: labels.status[status], severity: severities[status] });
