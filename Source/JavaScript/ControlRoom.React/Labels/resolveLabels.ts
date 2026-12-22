// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ControlRoomLabels } from './ControlRoomLabels.js';
import { defaultControlRoomLabels } from './defaultControlRoomLabels.js';

/**
 * Overrides of the labels, by section.
 */
export type ControlRoomLabelOverrides = { [Section in keyof ControlRoomLabels]?: Partial<ControlRoomLabels[Section]> };

/**
 * Lays overrides over the English texts.
 * @param overrides What to replace.
 * @returns Every label.
 */
export const resolveLabels = (overrides?: ControlRoomLabelOverrides): ControlRoomLabels => {
    const resolved = { ...defaultControlRoomLabels } as { [key: string]: object };
    for (const section of Object.keys(defaultControlRoomLabels) as (keyof ControlRoomLabels)[]) {
        resolved[section] = { ...defaultControlRoomLabels[section], ...overrides?.[section] };
    }

    return resolved as unknown as ControlRoomLabels;
};
