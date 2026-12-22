// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { appendFileSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { delimiter, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const script = fileURLToPath(new URL('./publish-tarballs.cjs', import.meta.url));

// Stands in for npm. The script under test runs with a PATH that holds only this and the archive tools, so the real npm
// can never be reached.
const fakeNpm = `#!${process.execPath}
const [command, target, ...flags] = process.argv.slice(2);
const listed = name => process.env[name].split(',').filter(_ => _.length > 0);
if (command === 'view') {
    const at = target.lastIndexOf('@');
    if (!listed('PUBLISHED').includes(target.slice(0, at))) process.exit(1);
    console.log(target.slice(at + 1));
    process.exit(0);
}
const name = require('path').basename(target, '.tgz');
require('fs').appendFileSync(process.env.CALLS, JSON.stringify({ command, name, flags }) + '\\n');
process.exit(listed('FAILING').includes(name) ? 1 : 0);
`;

const packages = {
    base: {},
    room: {},
    'room.react': { peerDependencies: { room: '1.0.0' } },
    host: { dependencies: { 'room.react': '1.0.0' } },
    optional: { optionalDependencies: { room: '1.0.0' } },
    tooling: { devDependencies: { room: '1.0.0' } },
    office: { dependencies: { base: '1.0.0' } },
};

const locate = tool => process.env.PATH.split(delimiter).map(_ => join(_, tool)).find(existsSync);

function publish(t, { failing = [], published = [], corrupt = [], withoutTarball = [] } = {}) {
    const directory = mkdtempSync(join(tmpdir(), 'publish-tarballs-'));
    t.after(() => rmSync(directory, { recursive: true, force: true }));
    const bin = join(directory, 'bin');
    mkdirSync(bin);
    writeFileSync(join(bin, 'npm'), fakeNpm, { mode: 0o755 });
    for (const tool of ['tar', 'gzip']) symlinkSync(locate(tool), join(bin, tool));

    for (const [name, manifest] of Object.entries(packages)) {
        const content = join(directory, 'content', name);
        mkdirSync(join(content, 'package'), { recursive: true });
        writeFileSync(join(content, 'package', 'package.json'), JSON.stringify({ name, version: '1.0.0', ...manifest }));
        const tarball = join(directory, `${name}.tgz`);
        assert.equal(spawnSync('tar', ['-czf', tarball, '-C', content, 'package']).status, 0);
        if (corrupt.includes(name)) writeFileSync(tarball, 'not a tarball');
        appendFileSync(join(directory, 'publish-order.txt'), withoutTarball.includes(name) ? `${name}\t1.0.0\n` : `${name}\t1.0.0\t${name}.tgz\n`);
    }

    const calls = join(directory, 'calls');
    const { status } = spawnSync(process.execPath, [script, directory], {
        env: { ...process.env, PATH: bin, CALLS: calls, FAILING: failing.join(','), PUBLISHED: published.join(',') },
    });
    const attempts = existsSync(calls) ? readFileSync(calls, 'utf8').trim().split('\n').map(_ => JSON.parse(_)) : [];
    return { status, attempts, names: attempts.map(_ => _.name) };
}

test('publishes every package in order with provenance and without lifecycle scripts', t => {
    const { status, attempts, names } = publish(t);
    assert.equal(status, 0);
    assert.deepEqual(names, Object.keys(packages));
    for (const { command, flags } of attempts) {
        assert.equal(command, 'publish');
        assert.deepEqual(flags, ['--provenance', '--ignore-scripts']);
    }
});

test('a failed package stops only what depends on it, directly or through another package', t => {
    const { status, names } = publish(t, { failing: ['room'] });
    assert.equal(status, 1);
    assert.deepEqual(names, ['base', 'room', 'tooling', 'office']);
});

test('an already published package still blocks what depends on it when its own dependency failed', t => {
    const { status, names } = publish(t, { failing: ['room'], published: ['room.react'] });
    assert.equal(status, 1);
    assert.deepEqual(names, ['base', 'room', 'tooling', 'office']);
});

for (const [description, broken] of [['a corrupt tarball', { corrupt: ['room'] }], ['no tarball name', { withoutTarball: ['room'] }]]) {
    test(`a package with ${description} is not published, nor is what depends on it`, t => {
        const { status, names } = publish(t, broken);
        assert.equal(status, 1);
        assert.deepEqual(names, ['base', 'tooling', 'office']);
    });
}

test('succeeds without publishing when every version is already published, also with a corrupt tarball', t => {
    const { status, names } = publish(t, { published: Object.keys(packages), corrupt: ['room'] });
    assert.equal(status, 0);
    assert.deepEqual(names, []);
});
