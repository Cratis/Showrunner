// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DialogResult, useDialogContext } from '@cratis/arc.react/dialogs';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { DialogInitialFocus } from '@cratis/components/Dialogs';
import { toast } from '@cratis/components/Notifications';
import { RestartOutcome, RestartWorkload } from '@cratis/showrunner.controlroom';
import { format } from '../Labels/format.js';
import { useControlRoomLabels } from '../Provider/ControlRoomContext.js';

/**
 * Props for {@link RestartWorkloadDialog}.
 */
export interface RestartWorkloadDialogProps {
    /** The environment. */
    environment: string;

    /** The namespace of the deployment. */
    namespace: string;

    /** The deployment. */
    deployment: string;
}

/**
 * Asks whether to restart one deployment, and restarts it through the environment's tunnel. It says what the environment answered. Open it with `useDialog`.
 */
export const RestartWorkloadDialog = ({ environment, namespace, deployment }: RestartWorkloadDialogProps) => {
    const labels = useControlRoomLabels();
    const { closeDialog } = useDialogContext<RestartWorkloadDialogProps>();
    const values = { workload: deployment, namespace };

    const answered = (outcome: RestartOutcome) => {
        if (outcome.succeeded) {
            toast.success({ title: format(labels.restart.succeeded, values) });
        } else {
            toast.error({ title: format(labels.restart.failed, { ...values, reason: outcome.errorCode }) });
        }

        closeDialog(DialogResult.Ok);
    };

    return (
        <CommandDialog<RestartWorkload, RestartOutcome>
            command={RestartWorkload}
            title={labels.restart.title}
            okLabel={labels.restart.ok}
            cancelLabel={labels.common.cancel}
            closeAriaLabel={labels.common.close}
            initialFocus={DialogInitialFocus.Cancel}
            initialValues={{ environment, namespace, deployment }}
            onSuccess={answered}>
            <p>{format(labels.restart.question, values)}</p>
        </CommandDialog>
    );
};
