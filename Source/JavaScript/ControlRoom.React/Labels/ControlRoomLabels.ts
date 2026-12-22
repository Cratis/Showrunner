// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Every text the control room components show. Replace any of them through {@link ControlRoomProvider}, for example to translate them.
 * A text with `{name}` in it has the value of that name put in.
 */
export interface ControlRoomLabels {
    /** Texts shared by the dialogs. */
    common: {
        /** Cancels a dialog. */
        cancel: string;

        /** Closes a dialog, as its accessible name. */
        close: string;
    };

    /** The list of environments. */
    environments: {
        /** The heading. */
        title: string;

        /** Shown when no environment is enrolled. */
        empty: string;

        /** Shown while loading. */
        loading: string;

        /** Shown when loading failed. */
        failed: string;

        /** Shown when the person may not operate. */
        unauthorized: string;

        /** The action that makes an enrollment. */
        enroll: string;

        /** The name column. */
        labelColumn: string;

        /** The identity column. */
        idColumn: string;

        /** The status column. */
        statusColumn: string;

        /** The version column. */
        versionColumn: string;

        /** The last heard from column. */
        lastSeenColumn: string;

        /** The certificate expiry column. */
        certificateColumn: string;
    };

    /** What an environment can be. */
    status: {
        /** Its tunnel is open. */
        connected: string;

        /** It is enrolled but its tunnel is not open. */
        offline: string;

        /** It was given a code that is not redeemed yet. */
        pending: string;

        /** It was revoked. */
        revoked: string;
    };

    /** One environment. */
    details: {
        /** The heading over its workloads. */
        workloads: string;

        /** Shown while its workloads load. */
        loadingWorkloads: string;

        /** Shown when it reports none. */
        noWorkloads: string;

        /** Shown when it is not connected, so there is nobody to ask. */
        notConnected: string;

        /** Shown when it is not enrolled. */
        notEnrolled: string;

        /** Shown for a revoked environment, with the reason. */
        revokedBecause: string;

        /** Shown for a pending environment, with when its code expires. */
        pendingUntil: string;

        /** The namespace column. */
        namespaceColumn: string;

        /** The workload column. */
        workloadColumn: string;

        /** The kind column. */
        kindColumn: string;

        /** The readiness column. */
        readyColumn: string;

        /** Restarts a workload. */
        restart: string;

        /** Revokes the environment. */
        revoke: string;
    };

    /** The enrollment dialog. */
    enroll: {
        /** The title. */
        title: string;

        /** The confirm button. */
        ok: string;

        /** The environment field. */
        environment: string;

        /** The name field. */
        label: string;

        /** The kernel code field. */
        kernelCode: string;

        /** The title of the dialog that shows the code. */
        bundleTitle: string;

        /** What to do with the code. */
        bundleHint: string;

        /** Copies the code. */
        copy: string;

        /** Said when it was copied. */
        copied: string;

        /** Says until when the code can be used. */
        expires: string;
    };

    /** The revoke dialog. */
    revoke: {
        /** The title. */
        title: string;

        /** The confirm button. */
        ok: string;

        /** The reason field. */
        reason: string;

        /** What revoking means. */
        explanation: string;
    };

    /** The restart dialog. */
    restart: {
        /** The title. */
        title: string;

        /** The confirm button. */
        ok: string;

        /** Asks whether to restart, with the workload. */
        question: string;

        /** Said when the environment restarted it. */
        succeeded: string;

        /** Said when it did not, with why. */
        failed: string;
    };
}
