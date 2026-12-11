// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ArcContext } from '@cratis/arc.react';
import { toast } from '@cratis/components/Notifications';
import { Guid } from '@cratis/fundamentals';
import { BillingInterval, CurrentCheckout, CurrentEntitlements, EntitlementSummary, Latest, Mine, PortalIntent, SeatStanding } from '@cratis/showrunner.boxoffice';
import { ReactNode, useContext, useEffect, useMemo, useState } from 'react';
import { checkoutOutcome, startCheckout as startCheckoutOnBackend } from '../Checkout/checkouts.js';
import { entitlementsOf } from '../Entitlements/entitlementModel.js';
import { EntitlementsContext } from '../Entitlements/EntitlementsContext.js';
import { BoxOfficeLabelOverrides, resolveLabels } from '../Labels/index.js';
import { linkToPortal, openInNewTab } from '../Portal/portalLinks.js';
import { BoxOfficeContext, BoxOfficeContextValue } from './BoxOfficeContext.js';

/**
 * Props for {@link BoxOfficeProvider}.
 */
export interface BoxOfficeProviderProps {
    /** The labels that replace the English defaults, for instance to localize them. */
    labels?: BoxOfficeLabelOverrides;

    /** The locale to format dates and numbers for; the browser's when not given. */
    locale?: string;

    /**
     * The entitlements to use instead of asking the backend. For stories, specifications and previews; leave it out in
     * the application.
     */
    entitlements?: EntitlementSummary;

    /**
     * Where the user stands with the tenant's seats, to use instead of asking the backend. For stories,
     * specifications and previews; leave it out in the application.
     */
    seat?: SeatStanding;

    /** Opens a link to the customer portal. Defaults to opening it in a new tab. */
    openLink?: (url: string) => void;

    /**
     * Gets the link that opens the customer portal, instead of asking the backend for a signed one. For stories and
     * specifications; leave it out in the application.
     */
    portalLink?: (intent: PortalIntent, offer?: Guid) => Promise<string | undefined>;

    /**
     * Starts buying an offer, instead of asking the backend. For stories and specifications; leave it out in the
     * application.
     */
    startCheckout?: (offer: Guid, interval: BillingInterval) => Promise<Guid | undefined>;

    /**
     * The latest attempt to buy, to use instead of observing the backend. For stories and specifications; leave it out in
     * the application.
     */
    latestCheckout?: CurrentCheckout;

    /** Sends the customer to the checkout. Defaults to going there in this tab, so they come back to it. */
    goToCheckout?: (url: string) => void;

    /** The application. */
    children?: ReactNode;
}

/**
 * Sends the customer to the checkout in this tab, so the operator's return brings them back to it.
 * @param url The checkout.
 */
function goHere(url: string): void {
    window.location.assign(url);
}

/**
 * Slots Box Office into an application: asks the backend what the signed-in user's tenant may do and where the user
 * stands with its seats, and gives {@link useEntitlements}, {@link RequiresModule}, the banners and the pages what they
 * need. Render it inside `<Arc>` and a `CratisComponentsProvider` with a toaster, once, around the shell.
 */
export const BoxOfficeProvider = ({ labels, locale, entitlements: preloaded, seat: preloadedSeat, openLink = openInNewTab, portalLink, startCheckout, latestCheckout, goToCheckout = goHere, children }: BoxOfficeProviderProps) => {
    const arc = useContext(ArcContext);
    const resolvedLabels = useMemo(() => resolveLabels(labels), [labels]);
    const [summaryResult, refreshSummary] = CurrentEntitlements.when(preloaded === undefined).use();
    const [seatResult, refreshSeat] = Mine.when(preloadedSeat === undefined).use();

    const [startedCheckout, setStartedCheckout] = useState<Guid | undefined>(undefined);
    const [observedCheckout] = Latest.when(startedCheckout !== undefined && latestCheckout === undefined).use();
    const latest = latestCheckout ?? (observedCheckout.isSuccess && observedCheckout.data?.checkout ? observedCheckout.data : undefined);
    const outcome = useMemo(() => checkoutOutcome(startedCheckout, latest), [startedCheckout, latest]);

    useEffect(() => {
        if (outcome.kind === 'pay') {
            setStartedCheckout(undefined);
            goToCheckout(outcome.url);
        } else if (outcome.kind === 'refused') {
            setStartedCheckout(undefined);
            toast.error({ title: resolvedLabels.common.checkoutFailed, description: outcome.reason || undefined });
        }
    }, [outcome, goToCheckout, resolvedLabels]);

    const summary = preloaded ?? (summaryResult.isSuccess && summaryResult.data?.modules ? summaryResult.data : undefined);
    const seat = preloadedSeat ?? (seatResult.isSuccess && seatResult.data?.status !== undefined ? seatResult.data : undefined);
    const entitlements = useMemo(() => entitlementsOf(summary), [summary]);

    const value = useMemo<BoxOfficeContextValue>(() => ({
        isProvided: true,
        labels: resolvedLabels,
        locale,
        seat,
        openPortal: async (intent: PortalIntent, offer?: Guid) => {
            try {
                const url = await (portalLink ? portalLink(intent, offer) : linkToPortal(arc, intent, offer));
                if (url) {
                    openLink(url);
                    return;
                }
            } catch {
                /* The toast below says what went wrong; the details are of no use to the user. */
            }

            toast.error({ title: resolvedLabels.common.portalFailed });
        },
        buy: async (offer: Guid, interval: BillingInterval = BillingInterval.monthly) => {
            try {
                const started = await (startCheckout ? startCheckout(offer, interval) : startCheckoutOnBackend(arc, offer, interval));
                if (started) {
                    setStartedCheckout(started);
                    return;
                }
            } catch {
                /* The toast below says what went wrong; the details are of no use to the user. */
            }

            toast.error({ title: resolvedLabels.common.checkoutFailed });
        },
        refresh: () => {
            void refreshSummary();
            void refreshSeat();
        }
    }), [resolvedLabels, locale, seat, arc, openLink, portalLink, startCheckout, refreshSummary, refreshSeat]);

    return (
        <BoxOfficeContext.Provider value={value}>
            <EntitlementsContext.Provider value={entitlements}>
                {children}
            </EntitlementsContext.Provider>
        </BoxOfficeContext.Provider>
    );
};
