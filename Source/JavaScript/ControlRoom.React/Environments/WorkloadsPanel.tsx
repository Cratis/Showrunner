// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import { Tag } from '@cratis/components/Display';
import { ControlRoomWorkloadView, Running } from '@cratis/showrunner.controlroom';
import { RestartWorkloadDialog } from '../Operating/RestartWorkloadDialog.js';
import { useControlRoomLabels } from '../Provider/ControlRoomContext.js';

/**
 * Props for {@link WorkloadsPanel}.
 */
export interface WorkloadsPanelProps {
    /** The environment to ask. */
    environment: string;
}

/**
 * The workloads an environment reports, asked through its tunnel, each with a button to restart it.
 */
export const WorkloadsPanel = ({ environment }: WorkloadsPanelProps) => {
    const labels = useControlRoomLabels();
    const [result] = Running.use({ environment });
    const [RestartDialog, showRestart] = useDialog(RestartWorkloadDialog);
    const workloads = result.data ?? [];

    return (
        <section className='control-room-panel' aria-label={labels.details.workloads}>
            <h4 className='control-room-panel__heading'>{labels.details.workloads}</h4>
            {result.isPerforming && workloads.length === 0 && <p className='control-room-hint'>{labels.details.loadingWorkloads}</p>}
            {!result.isPerforming && workloads.length === 0 && <p className='control-room-hint'>{labels.details.noWorkloads}</p>}
            {workloads.length > 0 && (
                <DataTableCore<ControlRoomWorkloadView> data={workloads} dataKey='name' emptyMessage={labels.details.noWorkloads}>
                    <Column<ControlRoomWorkloadView> field='namespace' header={labels.details.namespaceColumn} />
                    <Column<ControlRoomWorkloadView> field='name' header={labels.details.workloadColumn} />
                    <Column<ControlRoomWorkloadView> field='kind' header={labels.details.kindColumn} />
                    <Column<ControlRoomWorkloadView>
                        field='ready'
                        header={labels.details.readyColumn}
                        body={workload => <Tag value={`${workload.ready}/${workload.desired}`} severity={workload.healthy ? 'success' : 'warn'} />} />
                    <Column<ControlRoomWorkloadView>
                        header=''
                        body={workload => (
                            <Button
                                variant='outline'
                                size='small'
                                label={labels.details.restart}
                                onClick={() => void showRestart({ environment, namespace: workload.namespace, deployment: workload.name })} />
                        )} />
                </DataTableCore>
            )}
            <RestartDialog />
        </section>
    );
};
