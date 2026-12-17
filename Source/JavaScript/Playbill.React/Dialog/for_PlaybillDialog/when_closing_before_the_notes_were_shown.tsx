// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CratisComponentsProvider } from '@cratis/components';
import { act, cleanup, fireEvent, render } from '@testing-library/react';
import { PlaybillProvider } from '../../Configuration/index.js';
import { a_playbill_backend } from '../../given/a_playbill_backend.js';
import { aRelease } from '../../given/releases.js';
import { PlaybillDialog } from '../PlaybillDialog.js';

describe('when closing before the notes were shown', () => {
    let backend: a_playbill_backend;

    const open = async (settle: boolean) => {
        backend.releases = [aRelease({ version: '1.2.0', sections: [{ name: 'Added', markdown: '- A report page' }] })];
        backend.unreadVersions = ['1.2.0'];
        render(<CratisComponentsProvider><PlaybillProvider client={backend.client}><PlaybillDialog locale='en-US' /></PlaybillProvider></CratisComponentsProvider>);
        if (settle) {
            await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
        }
        fireEvent.click(document.querySelector('[role="dialog"]')!.querySelector('button:not([aria-label])')!);
    };

    beforeEach(() => { backend = new a_playbill_backend(); });

    afterEach(() => {
        cleanup();
        backend.restore();
    });

    describe('while they are loading', () => {
        beforeEach(() => open(false));

        it('should not record anything as seen', () => backend.marked.should.be.empty);
        it('should close', () => (document.querySelector('[role="dialog"]') === null).should.be.true);
    });

    describe('after they failed to load', () => {
        beforeEach(() => {
            backend.failing = true;
            return open(true);
        });

        it('should not record anything as seen', () => backend.marked.should.be.empty);
        it('should close', () => (document.querySelector('[role="dialog"]') === null).should.be.true);
    });
});
