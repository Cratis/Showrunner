// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ControlRoomLabels } from './ControlRoomLabels.js';

/**
 * The English texts.
 */
export const defaultControlRoomLabels: ControlRoomLabels = {
    common: {
        cancel: 'Cancel',
        close: 'Close'
    },
    environments: {
        title: 'Environments',
        empty: 'No environment is enrolled yet.',
        loading: 'Loading environments…',
        failed: 'The environments could not be loaded.',
        unauthorized: 'You may not operate environments.',
        enroll: 'Enroll an environment',
        labelColumn: 'Name',
        idColumn: 'Identity',
        statusColumn: 'Status',
        versionColumn: 'Version',
        lastSeenColumn: 'Last heard from',
        certificateColumn: 'Certificate valid until'
    },
    status: {
        connected: 'Connected',
        offline: 'Offline',
        pending: 'Waiting for its code',
        revoked: 'Revoked'
    },
    details: {
        workloads: 'Workloads',
        loadingWorkloads: 'Asking the environment…',
        noWorkloads: 'The environment reported no workloads.',
        notConnected: 'The environment is not connected, so there is nobody to ask.',
        notEnrolled: 'The environment has not redeemed its code yet.',
        revokedBecause: 'Revoked: {reason}',
        pendingUntil: 'Its code can be redeemed until {time}.',
        namespaceColumn: 'Namespace',
        workloadColumn: 'Workload',
        kindColumn: 'Kind',
        readyColumn: 'Ready',
        restart: 'Restart',
        revoke: 'Revoke'
    },
    enroll: {
        title: 'Enroll an environment',
        ok: 'Make the code',
        environment: 'Environment (lowercase letters, digits and dashes)',
        label: 'Name',
        kernelCode: 'Chronicle code (optional, to enroll the kernel with the same paste)',
        bundleTitle: 'Enrollment code',
        bundleHint: 'Paste this where the environment is connected. It is shown once and can be redeemed once.',
        copy: 'Copy',
        copied: 'Copied',
        expires: 'Valid until {time}.'
    },
    revoke: {
        title: 'Revoke the environment',
        ok: 'Revoke',
        reason: 'Why',
        explanation: 'Its connection is closed, it is not allowed to connect again, and its certificate is not renewed.'
    },
    restart: {
        title: 'Restart the workload',
        ok: 'Restart',
        question: 'Restart {workload} in {namespace}?',
        succeeded: 'The environment restarted {workload}.',
        failed: 'The environment did not restart {workload}: {reason}.'
    }
};
