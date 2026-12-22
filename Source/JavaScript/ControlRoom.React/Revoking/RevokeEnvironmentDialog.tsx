// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DialogResult, useDialogContext } from '@cratis/arc.react/dialogs';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { TextAreaField } from '@cratis/components/CommandForm';
import { DialogInitialFocus } from '@cratis/components/Dialogs';
import { RevokeEnvironment } from '@cratis/showrunner.controlroom';
import { useControlRoomLabels } from '../Provider/ControlRoomContext.js';

/**
 * Props for {@link RevokeEnvironmentDialog}.
 */
export interface RevokeEnvironmentDialogProps {
    /** The environment to revoke. */
    environment: string;
}

/**
 * Asks why an environment is revoked, and revokes it. Open it with `useDialog`.
 */
export const RevokeEnvironmentDialog = ({ environment }: RevokeEnvironmentDialogProps) => {
    const labels = useControlRoomLabels();
    const { closeDialog } = useDialogContext<RevokeEnvironmentDialogProps>();

    return (
        <CommandDialog<RevokeEnvironment>
            command={RevokeEnvironment}
            title={labels.revoke.title}
            subtitle={labels.revoke.explanation}
            okLabel={labels.revoke.ok}
            cancelLabel={labels.common.cancel}
            closeAriaLabel={labels.common.close}
            initialFocus={DialogInitialFocus.Content}
            initialValues={{ environment, reason: '' }}
            onSuccess={() => closeDialog(DialogResult.Ok)}>
            <TextAreaField<RevokeEnvironment> value={command => command.reason} title={labels.revoke.reason} rows={3} />
        </CommandDialog>
    );
};
