// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ArcConfiguration } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { BillingInterval, CheckoutStatus, CurrentCheckout, StartCheckout } from '@cratis/showrunner.boxoffice';

/**
 * What to do about the attempt to buy that was started.
 */
export type CheckoutOutcome =
    | { readonly kind: 'waiting' }
    | { readonly kind: 'pay'; readonly url: string }
    | { readonly kind: 'refused'; readonly reason: string };

/**
 * Says what to do about an attempt to buy, from the latest attempt the backend reports. An answer to an attempt other than the
 * one that was started is none: the backend keeps only the latest, so a newer attempt can have replaced it.
 * @param started The attempt that was started; nothing when none was.
 * @param latest The latest attempt the backend reports.
 * @returns What to do.
 */
export function checkoutOutcome(started: Guid | undefined, latest: CurrentCheckout | undefined): CheckoutOutcome {
    if (started === undefined || latest === undefined || latest.checkout?.toString() !== started.toString()) {
        return { kind: 'waiting' };
    }

    if (latest.status === CheckoutStatus.open && latest.url) {
        return { kind: 'pay', url: latest.url };
    }

    if (latest.status === CheckoutStatus.refused) {
        return { kind: 'refused', reason: latest.reason ?? '' };
    }

    return { kind: 'waiting' };
}

/**
 * Starts buying an offer: asks the backend to have the operator open a checkout, and says where in the product the customer
 * comes back to after paying.
 * @param arc The Arc configuration the application runs with.
 * @param offer The offer to buy.
 * @param interval How often it is charged.
 * @returns The id of the attempt; undefined when the backend refused it.
 */
export async function startCheckout(arc: ArcConfiguration, offer: Guid, interval: BillingInterval): Promise<Guid | undefined> {
    const command = new StartCheckout();
    command.setMicroservice(arc.microservice);
    command.setApiBasePath(arc.apiBasePath ?? '');
    command.setOrigin(arc.origin ?? '');
    command.setHttpHeadersCallback(arc.httpHeadersCallback ?? (() => ({})));
    command.offer = offer;
    command.interval = interval;
    command.returnPath = `${window.location.pathname}${window.location.search}`;

    const result = await command.execute();
    return result.isSuccess && result.response ? result.response : undefined;
}
