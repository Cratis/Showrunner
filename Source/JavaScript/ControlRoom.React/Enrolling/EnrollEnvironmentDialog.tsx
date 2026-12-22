// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DialogResult, useDialogContext } from '@cratis/arc.react/dialogs';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { InputTextField } from '@cratis/components/CommandForm';
import { DialogInitialFocus } from '@cratis/components/Dialogs';
import { CreateEnrollment, IssuedEnrollment } from '@cratis/showrunner.controlroom';
import { useControlRoomLabels } from '../Provider/ControlRoomContext.js';

/**
 * Asks which environment to enroll and makes its code. Open it with `useDialog`; it closes with the {@link IssuedEnrollment} once it is made.
 */
export const EnrollEnvironmentDialog = () => {
    const labels = useControlRoomLabels();
    const { closeDialog } = useDialogContext<object, IssuedEnrollment>();

    return (
        <CommandDialog<CreateEnrollment, IssuedEnrollment>
            command={CreateEnrollment}
            title={labels.enroll.title}
            okLabel={labels.enroll.ok}
            cancelLabel={labels.common.cancel}
            closeAriaLabel={labels.common.close}
            width='560px'
            initialFocus={DialogInitialFocus.Content}
            initialValues={{ environment: '', label: '', kernelCode: '' }}
            onSuccess={issued => closeDialog(DialogResult.Ok, issued)}>
            <div className='control-room-form'>
                <InputTextField<CreateEnrollment> value={command => command.environment} title={labels.enroll.environment} />
                <InputTextField<CreateEnrollment> value={command => command.label} title={labels.enroll.label} />
                <InputTextField<CreateEnrollment> value={command => command.kernelCode} title={labels.enroll.kernelCode} />
            </div>
        </CommandDialog>
    );
};
