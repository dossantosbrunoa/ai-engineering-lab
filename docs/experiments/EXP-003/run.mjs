// EXP-003: sends the protocol's five cases (A1, A2, A3, B1, B2) to the running LAB-002 API and saves the exact
// request and response bytes of each case, with a run record, in a new folder.
//
// Usage (from the repository root, with the API running on http://127.0.0.1:5080):
//   node docs/experiments/EXP-003/run.mjs <new output folder>
// The maintainer's runs use docs/experiments/EXP-003/run-1 and run-2. To reproduce the experiment, choose
// another folder, so the recorded evidence does not change. The script stops if the folder already exists.
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import os from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = resolve(here, '../../..')
const api = process.env.API_URL ?? 'http://127.0.0.1:5080'
const endpoint = `${api}/api/labs/vectorization/run`
const expectedDatasetSha256 = 'c0758f837bdefcb9c2993a09c0cb12919ffe55fe9d1aa84136299ea23e089855'

const sha256 = (bytes) => createHash('sha256').update(bytes).digest('hex')
const command = (file, args) => {
  try {
    return execFileSync(file, args, { cwd: root, encoding: 'utf8' }).trim()
  } catch (error) {
    return `unavailable: ${error.message.split('\n')[0]}`
  }
}

const outputArgument = process.argv[2]
if (!outputArgument) {
  console.error('Usage: node docs/experiments/EXP-003/run.mjs <new output folder>')
  process.exit(2)
}
const output = resolve(outputArgument)
if (existsSync(output)) {
  console.error(`The output folder already exists: ${output}. Choose a new folder; nothing was sent or changed.`)
  process.exit(2)
}

// The dataset is read from disk, never repeated here. A different file stops the run before any request.
const datasetBytes = readFileSync(join(root, 'datasets/vectorization/portuguese.json'))
const datasetSha256 = sha256(datasetBytes)
if (datasetSha256 !== expectedDatasetSha256) {
  console.error(`The dataset SHA-256 is ${datasetSha256}, not ${expectedDatasetSha256}. Nothing was sent.`)
  process.exit(2)
}
const baseline = JSON.parse(datasetBytes.toString('utf8'))
const extended = [...baseline, 'dorme'] // C+: D4 appended, the other documents unchanged.

const cases = [
  { id: 'a1', documents: baseline, strategy: 'bagOfWords', ngramSize: null },
  { id: 'a2', documents: baseline, strategy: 'ngrams', ngramSize: 2 },
  { id: 'a3', documents: baseline, strategy: 'tfidf', ngramSize: null },
  { id: 'b1', documents: extended, strategy: 'bagOfWords', ngramSize: null },
  { id: 'b2', documents: extended, strategy: 'tfidf', ngramSize: null },
]

mkdirSync(output, { recursive: true })
const record = {
  experiment: 'EXP-003',
  startedAt: new Date().toISOString(),
  timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
  timeZoneOffsetMinutes: -new Date().getTimezoneOffset(),
  apiUrl: endpoint,
  git: {
    commit: command('git', ['rev-parse', 'HEAD']),
    branch: command('git', ['rev-parse', '--abbrev-ref', 'HEAD']),
    workingTree: command('git', ['status', '--porcelain']) || 'clean',
  },
  versions: {
    dotnetSdk: command('dotnet', ['--version']),
    dotnetRuntimes: command('dotnet', ['--list-runtimes']).split('\n').filter((line) => line.startsWith('Microsoft.NETCore.App') || line.startsWith('Microsoft.AspNetCore.App')),
    node: process.version,
    os: `${os.type()} ${os.release()} ${os.arch()}`,
  },
  dataset: { path: 'datasets/vectorization/portuguese.json', bytes: datasetBytes.length, sha256: datasetSha256 },
  cases: [],
}
const saveRecord = () => writeFileSync(join(output, 'run.json'), JSON.stringify(record, null, 2) + '\n')
saveRecord()

for (const { id, documents, strategy, ngramSize } of cases) {
  // Serialized once: these exact bytes are saved and sent.
  const requestBytes = Buffer.from(JSON.stringify({ documents, strategy, ngramSize }), 'utf8')
  writeFileSync(join(output, `request-${id}.json`), requestBytes)
  const entry = { case: id, requestSha256: sha256(requestBytes) }
  record.cases.push(entry)

  let response
  try {
    response = await fetch(endpoint, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: requestBytes })
  } catch (error) {
    entry.error = String(error.message ?? error)
    saveRecord()
    console.error(`${id}: no response (${entry.error}). The request and the error were saved.`)
    process.exit(1)
  }

  const responseBytes = Buffer.from(await response.arrayBuffer())
  writeFileSync(join(output, `response-${id}.json`), responseBytes)
  Object.assign(entry, {
    httpStatus: response.status,
    contentType: response.headers.get('content-type'),
    responseSha256: sha256(responseBytes),
  })
  saveRecord()

  if (response.status !== 200) {
    console.error(`${id}: HTTP ${response.status}. The response and the run record were saved.`)
    process.exit(1)
  }
  // Only a parsed copy is used for the summary; the saved bytes are not changed.
  const { metrics } = JSON.parse(responseBytes.toString('utf8'))
  console.log(`${id}: HTTP 200, documents ${metrics.documentCount}, vocabulary ${metrics.vocabularySize}, terms ${metrics.termCount}`)
}

record.finishedAt = new Date().toISOString()
saveRecord()
console.log(`Saved in ${output}`)
