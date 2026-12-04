// EXP-005: sends every query text of queries.json to the running LAB-004 API with each configuration of the
// protocol (exact search; HNSW with several search efforts; IVFFlat with several numbers of lists searched) and saves
// what the evidence needs, without any Wikipedia text: record IDs, corpus source IDs, distances, the method the
// database used, the timed runs, recall, missed IDs and ties. The full responses, which contain passage excerpts and
// article titles, are written only to a folder outside the repository (FULL_OUTPUT), because the corpus is not
// approved for redistribution (LAB-004, "Corpus licensing and distribution").
//
// Usage (from the repository root, with the services of `docker compose --profile ai up -d --build` running):
//   FULL_OUTPUT=<folder outside the repository> node docs/experiments/EXP-005/run.mjs <new output folder>
// API_URL changes the API address (default: the Compose web proxy, http://127.0.0.1:8080). The script stops if the
// output folder exists, if the query file changed, or if the collection is not complete with ready indexes.
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import os from 'node:os'
import { dirname, join, relative, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = resolve(here, '../../..')
const api = `${process.env.API_URL ?? 'http://127.0.0.1:8080'}/api/labs/vector-database`
const k = 10
const efSearchLevels = [10, 20, 40, 100, 200]
// IVFFlat lists searched: 1, 2, 4, and every list of the index (4 or 10). The last one checks every vector.
const probeLevels = (lists) => [...new Set([1, 2, 4, lists])].filter((probes) => probes <= lists)
// Frozen before the first run. A different file stops the run before any request.
const queriesSha256 = '6148d3de662f9be70e6702dbb8da6f39efcd6af7f25820ff3e3a398068084984'

const sha256 = (bytes) => createHash('sha256').update(bytes).digest('hex')
const command = (file, args) => {
  try {
    return execFileSync(file, args, { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim()
  } catch (error) {
    return `unavailable: ${error.message.split('\n')[0]}`
  }
}
const post = async (path, body) => {
  const response = await fetch(`${api}/${path}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })
  return { status: response.status, bytes: Buffer.from(await response.arrayBuffer()) }
}

const outputArgument = process.argv[2]
const fullArgument = process.env.FULL_OUTPUT
if (!outputArgument || !fullArgument) {
  console.error('Usage: FULL_OUTPUT=<folder outside the repository> node docs/experiments/EXP-005/run.mjs <new output folder>')
  process.exit(2)
}
const output = resolve(outputArgument)
const full = resolve(fullArgument)
if (!relative(root, full).startsWith('..')) {
  console.error(`FULL_OUTPUT must be outside the repository: ${full}. Nothing was sent.`)
  process.exit(2)
}
for (const folder of [output, full]) {
  if (existsSync(folder)) {
    console.error(`The folder already exists: ${folder}. Choose a new folder; nothing was sent or changed.`)
    process.exit(2)
  }
}

// Line endings are normalized first, so a checkout that converts them to CRLF gives the same hash.
const queryBytes = Buffer.from(readFileSync(join(here, 'queries.json'), 'utf8').replaceAll('\r\n', '\n'), 'utf8')
if (queriesSha256 && sha256(queryBytes) !== queriesSha256) {
  console.error(`queries.json has SHA-256 ${sha256(queryBytes)}, expected ${queriesSha256}. Nothing was sent.`)
  process.exit(2)
}
const queries = JSON.parse(queryBytes.toString('utf8'))

const statusBefore = await post('status', {})
if (statusBefore.status !== 200) {
  console.error(`status: HTTP ${statusBefore.status}. Nothing was sent.`)
  process.exit(2)
}
const status = JSON.parse(statusBefore.bytes.toString('utf8'))
const ivfflat = status.indexes.find((index) => index.method === 'ivfflat')
if (!status.targetSizes.includes(status.seedRecordsInTarget) || !status.indexes.every((index) => index.ready) || status.seed.running) {
  console.error('The collection is not complete with ready indexes. Nothing was sent.')
  process.exit(2)
}

mkdirSync(output, { recursive: true })
mkdirSync(full, { recursive: true })

// Every configuration of one query. The order of the configurations is rotated from one query to the next, so
// that no configuration always runs first or right after the model loads.
const configurations = [
  { name: 'exact', body: { methods: ['exact'] } },
  ...efSearchLevels.map((efSearch) => ({ name: `hnsw-ef${efSearch}`, body: { methods: ['hnsw'], efSearch } })),
  ...probeLevels(ivfflat.lists).map((probes) => ({ name: `ivfflat-p${probes}`, body: { methods: ['ivfflat'], probes } })),
]

// What is kept in the repository: no excerpt, no title, no URL.
const item = (result) => ({ rank: result.rank, id: result.id, sourceId: result.source?.sourceId ?? null, distance: result.distance })
const sanitize = (response) => ({
  k: response.k,
  records: response.records,
  queryProfile: response.queryProfile,
  exactNeighbors: response.exactNeighbors.map(item),
  methods: response.methods.map((method) => ({
    method: method.method,
    methodUsed: method.methodUsed,
    planMatches: method.planMatches,
    results: method.results.map(item),
    medianMilliseconds: method.medianMilliseconds,
    timedRunsMilliseconds: method.timedRunsMilliseconds,
    recall: method.recall,
    missedExactIds: method.missedExactIds,
    boundaryTie: method.boundaryTie,
    settings: method.settings,
  })),
})

const record = {
  experiment: 'EXP-005',
  startedAt: new Date().toISOString(),
  timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
  apiUrl: api,
  k,
  queriesSha256: sha256(queryBytes),
  git: {
    commit: command('git', ['rev-parse', 'HEAD']),
    branch: command('git', ['rev-parse', '--abbrev-ref', 'HEAD']),
    workingTree: command('git', ['status', '--porcelain']) || 'clean',
  },
  versions: {
    node: process.version,
    os: `${os.type()} ${os.release()} ${os.arch()}`,
    cpu: os.cpus()[0]?.model ?? 'unknown',
    logicalCpus: os.cpus().length,
    totalMemoryBytes: os.totalmem(),
    docker: command('docker', ['version', '--format', '{{.Server.Version}}']),
    ollama: command('docker', ['compose', 'exec', '-T', 'ollama', 'ollama', '--version']),
    postgres: command('docker', ['compose', 'exec', '-T', 'postgres', 'psql', '-U', 'ai_lab', '-d', 'ai_lab', '-tAc', 'SHOW server_version']),
  },
  // The status without corpus text (it has none): corpus identity, model digest and the indexes as built.
  statusBefore: status,
  requests: [],
}
const saveRecord = () => writeFileSync(join(output, 'run.json'), JSON.stringify(record, null, 2) + '\n')
saveRecord()

let failures = 0
for (const [index, query] of queries.entries()) {
  const shift = index % configurations.length
  const ordered = [...configurations.slice(shift), ...configurations.slice(0, shift)]
  for (const configuration of ordered) {
    const name = `${query.id}-${configuration.name}`
    const body = { text: query.text, k, ...configuration.body }
    const entry = { query: query.id, configuration: configuration.name, request: body, sentAt: new Date().toISOString() }
    record.requests.push(entry)
    const started = performance.now()
    try {
      const response = await post('search', body)
      // Wall-clock time of the whole request (embedding included); the search time is the API's own measure.
      entry.elapsedMs = Math.round(performance.now() - started)
      entry.httpStatus = response.status
      writeFileSync(join(full, `response-${name}.json`), response.bytes)
      entry.fullResponseSha256 = sha256(response.bytes)
      if (response.status === 200) {
        writeFileSync(join(output, `result-${name}.json`), JSON.stringify(sanitize(JSON.parse(response.bytes.toString('utf8'))), null, 2) + '\n')
        console.log(`${name}: HTTP 200 (${entry.elapsedMs} ms)`)
      } else {
        failures++
        entry.problem = JSON.parse(response.bytes.toString('utf8'))
        console.error(`${name}: HTTP ${response.status}. Saved; the run continues.`)
      }
    } catch (error) {
      failures++
      entry.error = String(error.message ?? error)
      console.error(`${name}: no response (${entry.error}). Saved; the run continues.`)
    }
    saveRecord()
  }
}

const statusAfter = await post('status', {})
record.statusAfter = statusAfter.status === 200 ? JSON.parse(statusAfter.bytes.toString('utf8')) : `HTTP ${statusAfter.status}`
record.ollamaPs = command('docker', ['compose', 'exec', '-T', 'ollama', 'ollama', 'ps'])
record.finishedAt = new Date().toISOString()
record.failures = failures
saveRecord()
console.log(`Saved in ${output} (${failures} failed request(s)); full responses in ${full}`)
process.exit(failures === 0 ? 0 : 1)
