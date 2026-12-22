#!/usr/bin/env node
// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Publishes the tarballs `run-task-on-workspaces.js pack-version` packed, in the order it recorded in
// publish-order.txt, with npm provenance. It runs nothing from the packages themselves: no install, build or lifecycle
// script runs in the job that holds the OIDC token. A version that is already published is skipped, so a re-run
// completes a partial publish. A package that depends on one that failed to publish, directly or through another package,
// is not published; packages that do not depend on it still are. The run fails if any package was not published.

const fs = require('fs');
const path = require('path');
const spawn = require('child_process').spawnSync;

const directory = process.argv[2];
if (!directory) {
    console.error('Usage: publish-tarballs <directory with publish-order.txt and the tarballs>');
    process.exit(1);
}

const lines = fs.readFileSync(path.join(directory, 'publish-order.txt'), 'utf8').split('\n').filter(_ => _.length > 0);
if (lines.length === 0) {
    console.error('publish-order.txt lists nothing to publish');
    process.exit(1);
}

function isPublished(name, version) {
    const result = spawn('npm', ['view', `${name}@${version}`, 'version']);
    return result.status === 0 && result.stdout?.toString().trim() === version;
}

// Reads what a consumer installs with the package from the tarball itself, so it matches what npm would publish.
// Returns undefined when the manifest cannot be read.
function readDependencies(name, filename) {
    if (!filename) {
        console.log(`publish-order.txt names no tarball for '${name}'`);
        return undefined;
    }

    const result = spawn('tar', ['-xzOf', path.resolve(directory, filename), 'package/package.json']);
    if (result.status !== 0) {
        console.log(result.error?.message ?? result.stderr.toString().trim());
        return undefined;
    }

    try {
        const manifest = JSON.parse(result.stdout.toString());
        if (manifest.name !== name) {
            console.log(`${filename} contains '${manifest.name}', expected '${name}'`);
            return undefined;
        }
        return ['dependencies', 'peerDependencies', 'optionalDependencies'].flatMap(_ => Object.keys(manifest[_] ?? {}));
    } catch (error) {
        console.log(error.message);
        return undefined;
    }
}

const failed = [];
// The packages that failed or could not be read and everything that depends on them, including packages that are
// already published: those are not failures, but what depends on them must not be published either.
const blocked = new Set();
for (const line of lines) {
    const [name, version, filename] = line.split('\t');
    const dependencies = readDependencies(name, filename);
    const blockedDependencies = dependencies?.filter(_ => blocked.has(_)) ?? [];
    if (!dependencies || blockedDependencies.length > 0) blocked.add(name);

    if (isPublished(name, version)) {
        console.log(`Skipping '${name}' - version ${version} is already published`);
        continue;
    }

    if (!dependencies) {
        console.log(`Skipping '${name}' - its dependencies could not be read`);
        failed.push(name);
        continue;
    }

    if (blockedDependencies.length > 0) {
        console.log(`Skipping '${name}' - it depends on packages that failed to publish: ${blockedDependencies.join(', ')}`);
        failed.push(name);
        continue;
    }

    console.log(`Publishing '${name}' ${version} from ${filename}`);
    const result = spawn('npm', ['publish', path.resolve(directory, filename), '--provenance', '--ignore-scripts'], { stdio: 'inherit' });
    if (result.status !== 0 && !isPublished(name, version)) {
        console.log(`Error publishing '${name}'`);
        failed.push(name);
        blocked.add(name);
    }
}

if (failed.length > 0) {
    console.log(`\n${failed.length} package(s) were not published: ${failed.join(', ')}`);
    process.exit(1);
}
