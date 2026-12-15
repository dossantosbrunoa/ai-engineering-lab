// LAB-007 model download: the files of Qwen/Qwen3-0.6B-Base at one pinned revision (manifest.json, ADR-010).
// Each file is downloaded to a temporary name, checked against the manifest's size and SHA-256, and only then
// renamed into place. Files already present with the right size and hash are kept. No npm packages and no Python.
//
//   node prepare_model.mjs           download what is missing, then check every file
//   node prepare_model.mjs --check   check the files already present, without network access
import { createHash } from 'node:crypto';
import { createReadStream, createWriteStream } from 'node:fs';
import { readFile, rename, rm, stat } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { Readable } from 'node:stream';
import { pipeline } from 'node:stream/promises';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const here = dirname(fileURLToPath(import.meta.url));
const manifest = JSON.parse(await readFile(join(here, 'manifest.json'), 'utf8'));
const { values } = parseArgs({ options: { check: { type: 'boolean', default: false } } });

const mib = (bytes) => `${(bytes / 1024 / 1024).toFixed(1)} MiB`;

async function sha256Of(path) {
  const hash = createHash('sha256');
  await pipeline(createReadStream(path), hash);
  return hash.digest('hex');
}

/** 'ok', 'missing' or a short reason why the file on disk does not match the manifest. */
async function checkFile(file) {
  const path = join(here, file.name);
  let size;
  try {
    size = (await stat(path)).size;
  } catch {
    return 'missing';
  }
  if (size !== file.size) return `size ${size}, expected ${file.size}`;
  const sha = await sha256Of(path);
  return sha === file.sha256 ? 'ok' : `sha256 ${sha}, expected ${file.sha256}`;
}

async function download(file) {
  const url = manifest.source.replace('{revision}', manifest.revision).replace('{file}', file.name);
  const temporary = join(here, `${file.name}.partial`);
  await rm(temporary, { force: true });

  const response = await fetch(url, { redirect: 'follow' });
  if (!response.ok || !response.body) throw new Error(`${file.name}: HTTP ${response.status} from ${url}`);

  const hash = createHash('sha256');
  let received = 0;
  let reported = 0;
  const counted = Readable.fromWeb(response.body).on('data', (chunk) => {
    hash.update(chunk);
    received += chunk.length;
    if (file.size > 50 * 1024 * 1024 && received - reported >= 100 * 1024 * 1024) {
      reported = received;
      console.log(`  ${file.name}: ${mib(received)} of ${mib(file.size)}`);
    }
  });
  await pipeline(counted, createWriteStream(temporary));

  const sha = hash.digest('hex');
  if (received !== file.size || sha !== file.sha256) {
    await rm(temporary, { force: true });
    throw new Error(`${file.name}: downloaded ${received} bytes with sha256 ${sha}; expected ${file.size} bytes and ${file.sha256}`);
  }
  await rename(temporary, join(here, file.name));
}

let failed = false;
for (const file of manifest.files) {
  const status = await checkFile(file);
  if (status === 'ok') {
    console.log(`ok       ${file.name}`);
    continue;
  }
  if (values.check) {
    console.log(`${status === 'missing' ? 'missing ' : 'INVALID '} ${file.name}${status === 'missing' ? '' : `: ${status}`}`);
    failed = true;
    continue;
  }
  // A file with the wrong content is never overwritten in place: the new download replaces it only after its check.
  console.log(`download ${file.name} (${mib(file.size)})${status === 'missing' ? '' : `, replacing a file with ${status}`}`);
  try {
    await download(file);
    console.log(`ok       ${file.name}`);
  } catch (error) {
    console.error(`FAILED   ${error.message}`);
    failed = true;
  }
}

console.log(failed ? 'Some files are missing or invalid.' : `All files match ${manifest.model} at revision ${manifest.revision}.`);
process.exitCode = failed ? 1 : 0;
