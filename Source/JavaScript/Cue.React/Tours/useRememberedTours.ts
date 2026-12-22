// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useRef, useState } from 'react';

/** Remembers tours recorded on this device before they come back from the server. */
export const useRememberedTours = () => {
    const [tours, setTours] = useState<ReadonlySet<string>>(() => new Set());
    const latest = useRef(tours);

    const remember = useCallback((tour: string) => {
        if (latest.current.has(tour)) {
            return false;
        }

        // An action may be repeated before React renders the new state.
        latest.current = new Set(latest.current).add(tour);
        setTours(latest.current);
        return true;
    }, []);

    return [tours, remember] as const;
};
