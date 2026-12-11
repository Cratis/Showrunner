// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, ButtonProps } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { BillingInterval, PortalIntent } from '@cratis/showrunner.boxoffice';
import { useState } from 'react';
import { useBoxOfficeContext } from '../Provider/BoxOfficeContext.js';
import { useEntitlementsContext } from '../Entitlements/EntitlementsContext.js';

/**
 * Props for {@link PortalButton}.
 */
export interface PortalButtonProps extends Pick<ButtonProps, 'variant' | 'tone' | 'size' | 'className' | 'icon'> {
    /** What the user wants to do in the customer portal. */
    intent: PortalIntent;

    /** The text of the button. */
    label: string;

    /** The offer the user looked at, when they did. */
    offer?: Guid;

    /** How often the offer is charged when it is bought; monthly when not given. */
    interval?: BillingInterval;
}

/**
 * A button to buy, try or change plan. Buying or changing to an offer the user looked at goes straight to the
 * operator's checkout and back; anything else opens the operator's customer portal with a signed link, and is not shown
 * when the product has no customer portal.
 */
export const PortalButton = ({ intent, label, offer, interval, variant = 'solid', ...rest }: PortalButtonProps) => {
    const { openPortal, buy } = useBoxOfficeContext();
    const buysDirectly = offer !== undefined && intent !== PortalIntent.try;
    const { canOpenPortal } = useEntitlementsContext();
    const [isOpening, setIsOpening] = useState(false);

    if (!buysDirectly && !canOpenPortal) {
        return null;
    }

    const open = async () => {
        setIsOpening(true);
        try {
            await (buysDirectly ? buy(offer, interval) : openPortal(intent, offer));
        } finally {
            setIsOpening(false);
        }
    };

    return <Button {...rest} variant={variant} label={label} loading={isOpening} onClick={() => void open()} />;
};
