// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { BoxOfficeLabelOverrides } from '../BoxOfficeLabels.js';
import { defaultBoxOfficeLabels } from '../defaultBoxOfficeLabels.js';
import { resolveLabels } from '../resolveLabels.js';

describe('when resolving a catalog from before the payment buttons', () => {
    // Complete as of before 3.6.1; typing it as BoxOfficeLabelOverrides is what keeps it compiling.
    const catalog: BoxOfficeLabelOverrides = {
        ...defaultBoxOfficeLabels,
        plan: {
            title: 'Plan',
            modulesTitle: 'Moduler',
            offersTitle: 'Tilbud',
            noModules: 'Ingen moduler',
            noOffers: 'Ingen tilbud',
            includedSeats: '{count} seter',
            includedModules: 'Moduler',
            perMonth: '{price} per måned',
            perYear: '{price} per år',
            buy: 'Kjøp',
            try: 'Prøv',
            changePlan: 'Bytt plan',
            onTrial: 'Prøveperiode, {days} dager igjen',
            withSeats: '{seats} seter'
        }
    };
    const labels = resolveLabels(catalog);

    it('should use the catalog\'s texts', () => labels.plan.title.should.equal('Plan'));
    it('should show the default monthly button', () => labels.plan.monthlyButton.should.equal(defaultBoxOfficeLabels.plan.monthlyButton));
    it('should show the default yearly button', () => labels.plan.yearlyButton.should.equal(defaultBoxOfficeLabels.plan.yearlyButton));
});
