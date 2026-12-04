// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { satisfies } from 'semver';

const packageRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const manifest = JSON.parse(readFileSync(join(packageRoot, 'package.json'), 'utf-8')) as {
    name: string;
    dependencies?: Record<string, string>;
    peerDependencies?: Record<string, string>;
};

describe('when reading the manifest', () => {
    it('should be the notes react package', () => manifest.name.should.equal('@cratis/showrunner.notes.react'));
    it('should depend on the notes proxies package', () => (manifest.dependencies ?? {}).should.have.property('@cratis/showrunner.notes'));
    const peers = manifest.peerDependencies ?? {};
    for (const peer of ['@cratis/arc', '@cratis/arc.react']) {
        for (const version of ['24.8.0', '25.0.0', '25.18.0']) {
            it(`should accept ${peer} ${version}`, () => satisfies(version, peers[peer]).should.be.true);
        }
        it(`should not accept ${peer} before part identity`, () => satisfies('24.7.0', peers[peer]).should.be.false);
    }
    it('should accept the first components release compatible with arc 25', () => satisfies('4.63.2', peers['@cratis/components']).should.be.true);
    it('should not accept components from before arc 25 support', () => satisfies('4.63.1', peers['@cratis/components']).should.be.false);
    it('should not point at a local file', () => JSON.stringify(manifest).should.not.contain('file:'));
});
