// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CratisComponentsProvider } from '@cratis/components';
import { EntitlementSummary, SeatStanding } from '@cratis/showrunner.boxoffice';
import { ReactNode } from 'react';
import { BoxOfficeProvider } from '../Provider/BoxOfficeProvider.js';
import { summaryOf } from './boxOfficeData.js';

/**
 * Props for {@link BoxOfficeHarness}.
 */
export interface BoxOfficeHarnessProps {
    /** What the tenant may do; a licensed tenant when not given. */
    entitlements?: EntitlementSummary;

    /** Where the user stands with the seats. */
    seat?: SeatStanding;

    /** Opens a link; nothing happens when not given. */
    openLink?: (url: string) => void;

    /** Gets the link to the customer portal; a fixed link when not given. */
    portalLink?: Parameters<typeof BoxOfficeProvider>[0]['portalLink'];

    /** Starts buying an offer; not given means the backend is asked. */
    startCheckout?: Parameters<typeof BoxOfficeProvider>[0]['startCheckout'];

    /** The latest attempt to buy the backend reports. */
    latestCheckout?: Parameters<typeof BoxOfficeProvider>[0]['latestCheckout'];

    /** Sends the customer to the checkout; nothing happens when not given. */
    goToCheckout?: (url: string) => void;

    /** What to show. */
    children?: ReactNode;
}

/**
 * Renders Box Office components with the entitlements and seat given instead of asking a backend, for specifications and
 * stories.
 */
export const BoxOfficeHarness = ({
    entitlements,
    seat,
    openLink = () => undefined,
    portalLink = () => Promise.resolve('https://portal.example.com/box-office?signed'),
    startCheckout,
    latestCheckout,
    goToCheckout = () => undefined,
    children
}: BoxOfficeHarnessProps) => (
    <CratisComponentsProvider>
        <BoxOfficeProvider
            entitlements={entitlements ?? summaryOf()}
            seat={seat}
            locale='en-US'
            openLink={openLink}
            portalLink={portalLink}
            startCheckout={startCheckout}
            latestCheckout={latestCheckout}
            goToCheckout={goToCheckout}>
            {children}
        </BoxOfficeProvider>
    </CratisComponentsProvider>
);
