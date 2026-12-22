// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { format } from '../format.js';
import { resolveLabels } from '../resolveLabels.js';

describe('when putting values into a text', () => {
    it('should replace each name with its value', () => format('Restart {workload} in {namespace}?', { workload: 'core', namespace: 'prod' }).should.equal('Restart core in prod?'));
    it('should leave a name it has no value for', () => format('Why: {reason}', {}).should.equal('Why: {reason}'));
    it('should keep the English texts a language does not replace', () => resolveLabels({ common: { cancel: 'Avbryt' } }).common.close.should.equal('Close'));
    it('should replace the texts a language gives', () => resolveLabels({ common: { cancel: 'Avbryt' } }).common.cancel.should.equal('Avbryt'));
});
