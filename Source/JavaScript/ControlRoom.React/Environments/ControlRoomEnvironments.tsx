// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DialogResult, useDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Column, DataTableForObservableQuery } from '@cratis/components/DataTables';
import { Tag } from '@cratis/components/Display';
import { ControlRoomEnvironment, IssuedEnrollment, Overview } from '@cratis/showrunner.controlroom';
import { useState } from 'react';
import { EnrollEnvironmentDialog } from '../Enrolling/EnrollEnvironmentDialog.js';
import { EnrollmentBundleDialog } from '../Enrolling/EnrollmentBundleDialog.js';
import { useControlRoomContext } from '../Provider/ControlRoomContext.js';
import { badgeFor, statusOf } from './environmentStatus.js';
import { EnvironmentDetails } from './EnvironmentDetails.js';
import { formatTime } from './formatTime.js';

/**
 * Props for {@link ControlRoomEnvironments}.
 */
export interface ControlRoomEnvironmentsProps {
    /** Additional class name for the root. */
    className?: string;
}

/**
 * The environments a control plane operates, as they change: whether each is connected, its version and when it was last heard from. Selecting
 * one shows its workloads with a restart for each, and lets it be revoked. A button makes the enrollment code of a new environment.
 *
 * It needs the `DialogComponents` registration and a `CratisComponentsProvider` with a toaster above it, and the person must pass the
 * control room's authorization policy.
 */
export const ControlRoomEnvironments = ({ className }: ControlRoomEnvironmentsProps) => {
    const { labels, locale } = useControlRoomContext();
    const [selected, setSelected] = useState<ControlRoomEnvironment | null>(null);
    const [EnrollDialog, showEnroll] = useDialog<IssuedEnrollment>(EnrollEnvironmentDialog);
    const [BundleDialog, showBundle] = useDialog(EnrollmentBundleDialog);

    const enroll = async () => {
        const [result, issued] = await showEnroll();
        if (result === DialogResult.Ok && issued) {
            void showBundle({ issued });
        }
    };

    return (
        <div className={['control-room', className].filter(Boolean).join(' ')}>
            <div className='control-room__toolbar'>
                <h2 className='control-room__title'>{labels.environments.title}</h2>
                <Button variant='solid' tone='accent' size='small' label={labels.environments.enroll} onClick={() => void enroll()} />
            </div>
            <DataTableForObservableQuery<Overview, ControlRoomEnvironment, object>
                query={Overview}
                dataKey='id'
                emptyMessage={labels.environments.empty}
                loadingMessage={labels.environments.loading}
                failureMessage={labels.environments.failed}
                unauthorizedMessage={labels.environments.unauthorized}
                selectionMode='single'
                selection={selected}
                onSelectionChange={event => setSelected(event.value ?? null)}>
                <Column<ControlRoomEnvironment> field='label' header={labels.environments.labelColumn} />
                <Column<ControlRoomEnvironment> field='id' header={labels.environments.idColumn} />
                <Column<ControlRoomEnvironment>
                    field='connected'
                    header={labels.environments.statusColumn}
                    body={environment => {
                        const badge = badgeFor(statusOf(environment), labels);
                        return <Tag value={badge.label} severity={badge.severity} />;
                    }} />
                <Column<ControlRoomEnvironment> field='version' header={labels.environments.versionColumn} />
                <Column<ControlRoomEnvironment> field='lastSeen' header={labels.environments.lastSeenColumn} body={environment => formatTime(environment.lastSeen, locale)} />
                <Column<ControlRoomEnvironment>
                    field='certificateNotAfter'
                    header={labels.environments.certificateColumn}
                    body={environment => formatTime(environment.certificateNotAfter, locale)} />
            </DataTableForObservableQuery>
            {selected && <EnvironmentDetails key={selected.id} environment={selected} />}
            <EnrollDialog />
            <BundleDialog />
        </div>
    );
};
