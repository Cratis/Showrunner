// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { IssuedEnrollment } from '@cratis/showrunner.controlroom';
import { Button } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { toast } from '@cratis/components/Notifications';
import { formatTime } from '../Environments/formatTime.js';
import { format } from '../Labels/format.js';
import { useControlRoomContext } from '../Provider/ControlRoomContext.js';

/**
 * Props for {@link EnrollmentBundleDialog}.
 */
export interface EnrollmentBundleDialogProps {
    /** What was made. */
    issued: IssuedEnrollment;
}

/**
 * Shows the code that was made, once, with a button to copy it. Open it with `useDialog`.
 */
export const EnrollmentBundleDialog = ({ issued }: EnrollmentBundleDialogProps) => {
    const { labels, locale } = useControlRoomContext();

    const copy = () => {
        void navigator.clipboard.writeText(issued.bundle).then(() => toast.success({ title: labels.enroll.copied }));
    };

    return (
        <Dialog
            title={labels.enroll.bundleTitle}
            subtitle={labels.enroll.bundleHint}
            width='640px'
            buttons={null}
            dismissable
            initialFocus={DialogInitialFocus.Content}
            closeAriaLabel={labels.common.close}>
            <div className='control-room-form'>
                <textarea className='control-room-bundle' readOnly rows={6} value={issued.bundle} aria-label={labels.enroll.bundleTitle} onFocus={event => event.currentTarget.select()} />
                <p className='control-room-hint'>{format(labels.enroll.expires, { time: formatTime(issued.expiresAt, locale) })}</p>
                <div>
                    <Button variant='solid' tone='accent' size='small' label={labels.enroll.copy} onClick={copy} />
                </div>
            </div>
        </Dialog>
    );
};
