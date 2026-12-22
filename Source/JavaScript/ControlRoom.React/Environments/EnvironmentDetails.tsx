// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { ControlRoomEnvironment } from '@cratis/showrunner.controlroom';
import { format } from '../Labels/format.js';
import { useControlRoomContext } from '../Provider/ControlRoomContext.js';
import { RevokeEnvironmentDialog } from '../Revoking/RevokeEnvironmentDialog.js';
import { statusOf } from './environmentStatus.js';
import { formatTime } from './formatTime.js';
import { WorkloadsPanel } from './WorkloadsPanel.js';

/**
 * Props for {@link EnvironmentDetails}.
 */
export interface EnvironmentDetailsProps {
    /** The environment. */
    environment: ControlRoomEnvironment;
}

/**
 * What can be said about one environment, and what can be done with it: its workloads while it is connected, and revoking it.
 */
export const EnvironmentDetails = ({ environment }: EnvironmentDetailsProps) => {
    const { labels, locale } = useControlRoomContext();
    const [RevokeDialog, showRevoke] = useDialog(RevokeEnvironmentDialog);
    const status = statusOf(environment);

    return (
        <div className='control-room-details'>
            <div className='control-room-details__toolbar'>
                <h3 className='control-room-details__title'>{environment.label || environment.id}</h3>
                {status !== 'revoked' && (
                    <Button variant='outline' tone='critical' size='small' label={labels.details.revoke} onClick={() => void showRevoke({ environment: environment.id })} />
                )}
            </div>
            {status === 'revoked' && <Message severity='error' text={format(labels.details.revokedBecause, { reason: environment.revokedReason })} />}
            {status === 'pending' && <Message severity='info' text={format(labels.details.pendingUntil, { time: formatTime(environment.enrollmentExpiresAt, locale) })} />}
            {status === 'offline' && <Message severity='warn' text={labels.details.notConnected} />}
            {status === 'connected' && <WorkloadsPanel environment={environment.id} />}
            <RevokeDialog />
        </div>
    );
};
