import { cp, rm } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const clientDirectory = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const angularOutputDirectory = resolve(clientDirectory, 'dist/client/browser');
const apiWebRootDirectory = resolve(clientDirectory, '../api/wwwroot');

if (!existsSync(resolve(angularOutputDirectory, 'index.html'))) {
  throw new Error(`Angular output was not found at ${angularOutputDirectory}.`);
}

await rm(apiWebRootDirectory, { recursive: true, force: true });
await cp(angularOutputDirectory, apiWebRootDirectory, { recursive: true });
console.log(`Copied Angular output to ${apiWebRootDirectory}.`);
