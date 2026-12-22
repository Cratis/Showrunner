// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';
import { ControlRoomLabels } from '../Labels/ControlRoomLabels.js';
import { resolveLabels } from '../Labels/resolveLabels.js';

/**
 * What the control room components share.
 */
export interface ControlRoomContextValue {
    /** The texts. */
    labels: ControlRoomLabels;

    /** The language dates are written in; the browser's when not given. */
    locale?: string;
}

/**
 * The context {@link ControlRoomProvider} fills. Without a provider the components speak English.
 */
export const ControlRoomContext = createContext<ControlRoomContextValue>({ labels: resolveLabels() });

/**
 * Gets the texts and the language.
 * @returns The context.
 */
export const useControlRoomContext = (): ControlRoomContextValue => useContext(ControlRoomContext);

/**
 * Gets the texts.
 * @returns The labels.
 */
export const useControlRoomLabels = (): ControlRoomLabels => useContext(ControlRoomContext).labels;
