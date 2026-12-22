// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useMemo } from 'react';
import { ControlRoomLabelOverrides, resolveLabels } from '../Labels/resolveLabels.js';
import { ControlRoomContext } from './ControlRoomContext.js';

/**
 * Props for {@link ControlRoomProvider}.
 */
export interface ControlRoomProviderProps {
    /** Texts to replace, by section; the rest stay English. */
    labels?: ControlRoomLabelOverrides;

    /** The language dates are written in. */
    locale?: string;

    /** What to render. */
    children: ReactNode;
}

/**
 * Gives the control room components their texts and language. It is optional: without it they speak English.
 * Render it inside `<Arc>`, the `DialogComponents` registration and a `CratisComponentsProvider` with a toaster.
 */
export const ControlRoomProvider = ({ labels, locale, children }: ControlRoomProviderProps) => {
    const value = useMemo(() => ({ labels: resolveLabels(labels), locale }), [labels, locale]);
    return <ControlRoomContext.Provider value={value}>{children}</ControlRoomContext.Provider>;
};
