// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { MyNote, NoteStatus, NoteTarget } from '@cratis/showrunner.notes';
import { LocationParts } from '../Context/formatLocation.js';

export const knownSlices: LocationParts[] = [
    { module: 'Orders', feature: 'Editing', slice: 'Change order' },
    { module: 'Orders', feature: 'Listing', slice: 'Order list' },
    { module: 'Billing', feature: 'Invoices', slice: 'Send invoice' }
];

const aNote = (text: string, status: NoteStatus, statusDetail: string, lastActivityAt: string): MyNote => Object.assign(new MyNote(), {
    id: Guid.create(),
    text,
    status,
    statusDetail,
    target: NoteTarget.context,
    location: { module: 'Orders', feature: 'Editing', slice: 'Change order' },
    screen: { screenId: '', screenName: 'Order details', screenPath: '/orders/42' },
    slices: [],
    component: '',
    propertyChanges: [],
    lastActivityAt: new Date(lastActivityAt)
});

export const myNotes: MyNote[] = [
    aNote('The save button is hard to find', NoteStatus.given, '', '2026-11-01T10:00:00Z'),
    aNote('The order list is slow to load', NoteStatus.acknowledged, '', '2026-10-20T10:00:00Z'),
    aNote('Show the delivery date on the order', NoteStatus.addressed, '2.4.0', '2026-10-10T10:00:00Z'),
    aNote('Make the whole page pink', NoteStatus.declined, 'Not in line with the design system', '2026-10-01T10:00:00Z'),
    aNote('Duplicate of another note', NoteStatus.withdrawn, '', '2026-09-20T10:00:00Z')
];
