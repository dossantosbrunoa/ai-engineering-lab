// EXP-004: sends every case of both LAB-003 datasets (Portuguese, then English) to the running LAB-003 API, in
// file order, and saves the exact request and response bytes of each case, with a run record, in a new folder.
//
// Usage (from the repository root, with `docker compose --profile ai up --build` running and the model pulled):
//   node docs/experiments/EXP-004/run.mjs <new output folder>
// The recorded runs are docs/experiments/EXP-004/run-1 and run-2. To reproduce the experiment, choose another
// folder, so the recorded evidence does not change. The script stops if the folder already exists.
//
// API_URL changes the API address (default: the Compose web proxy, http://127.0.0.1:8080). The model digest is
// read from the Compose `ollama` service before and after the requests; with a native Ollama, set
// OLLAMA_TAGS_COMMAND=none and record the digest by hand.
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import os from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = resolve(here, '../../..')
const api = process.env.API_URL ?? 'http://127.0.0.1:8080'
const endpoint = `${api}/api/labs/text-embeddings/run`
const model = 'embeddinggemma:300m-qat-q4_0'

// Frozen before the first run (see the protocol). A different file stops the run before any request.
const datasets = [
  { locale: 'pt-BR', path: 'datasets/text-embeddings/portuguese.json', bytes: 1734, sha256: '830baf69001fad52e5a317b04bc8b26a071d5b964d90aeba4f167050ebd989cd' },
  { locale: 'en-US', path: 'datasets/text-embeddings/english.json', bytes: 1623, sha256: '7d8c730f5c088b72a4ade897b84e2246f26c7d3f5b4e1d5e40d7638daf87fb4b' },
]

const sha256 = (bytes) => createHash('sha256').update(bytes).digest('hex')
const command = (file, args) => {
  try {
    return execFileSync(file, args, { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim()
  } catch (error) {
    return `unavailable: ${error.message.split('\n')[0]}`
  }
}

// Ollama's own description of the model (name, full digest, size, quantization), asked inside the container
// because the Compose setup publishes no Ollama port.
function ollamaModel() {
  if (process.env.OLLAMA_TAGS_COMMAND === 'none') return 'not read: native Ollama, recorded by hand'
  const raw = command('docker', [
    'compose', 'exec', '-T', 'ollama', 'bash', '-c',
    'exec 3<>/dev/tcp/127.0.0.1/11434; printf "GET /api/tags HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n" >&3; cat <&3',
  ])
  const body = raw.slice(raw.indexOf('{'))
  try {
    const found = JSON.parse(body).models.find((item) => item.name === model)
    return found ? { name: found.name, digest: found.digest, size: found.size, details: found.details } : `not found in: ${body}`
  } catch {
    return `unreadable: ${raw.split('\n')[0]}`
  }
}

const outputArgument = process.argv[2]
if (!outputArgument) {
  console.error('Usage: node docs/experiments/EXP-004/run.mjs <new output folder>')
  process.exit(2)
}
const output = resolve(outputArgument)
if (existsSync(output)) {
  console.error(`The output folder already exists: ${output}. Choose a new folder; nothing was sent or changed.`)
  process.exit(2)
}

// The datasets are read from disk, never repeated here.
const loaded = datasets.map((dataset) => {
  const bytes = readFileSync(join(root, dataset.path))
  const actual = { bytes: bytes.length, sha256: sha256(bytes) }
  if (actual.bytes !== dataset.bytes || actual.sha256 !== dataset.sha256) {
    console.error(`${dataset.path}: ${actual.bytes} bytes, SHA-256 ${actual.sha256}; expected ${dataset.bytes} bytes, ${dataset.sha256}. Nothing was sent.`)
    process.exit(2)
  }
  return { ...dataset, cases: JSON.parse(bytes.toString('utf8')) }
})

mkdirSync(output, { recursive: true })
const record = {
  experiment: 'EXP-004',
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
    node: process.version,
    os: `${os.type()} ${os.release()} ${os.arch()}`,
    cpu: os.cpus()[0]?.model ?? 'unknown',
    logicalCpus: os.cpus().length,
    totalMemoryBytes: os.totalmem(),
    docker: command('docker', ['version', '--format', '{{.Server.Version}}']),
    ollama: command('docker', ['compose', 'exec', '-T', 'ollama', 'ollama', '--version']),
  },
  modelBefore: ollamaModel(),
  datasets: loaded.map(({ locale, path, bytes, sha256: hash }) => ({ locale, path, bytes, sha256: hash })),
  cases: [],
}
const saveRecord = () => writeFileSync(join(output, 'run.json'), JSON.stringify(record, null, 2) + '\n')
saveRecord()

let failures = 0
for (const { locale, cases } of loaded) {
  for (const { id, textA, textB } of cases) {
    const name = `${locale}-${id}`
    // Serialized once: these exact bytes are saved and sent.
    const requestBytes = Buffer.from(JSON.stringify({ textA, textB }), 'utf8')
    writeFileSync(join(output, `request-${name}.json`), requestBytes)
    const entry = { locale, case: id, requestSha256: sha256(requestBytes), sentAt: new Date().toISOString() }
    record.cases.push(entry)

    const started = performance.now()
    try {
      const response = await fetch(endpoint, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: requestBytes })
      const responseBytes = Buffer.from(await response.arrayBuffer())
      writeFileSync(join(output, `response-${name}.json`), responseBytes)
      Object.assign(entry, {
        httpStatus: response.status,
        contentType: response.headers.get('content-type'),
        responseSha256: sha256(responseBytes),
        // Wall-clock time of the request, recorded only to show which request loaded the model; not a benchmark.
        elapsedMs: Math.round(performance.now() - started),
      })
      if (response.status === 200) {
        const { cosineSimilarity } = JSON.parse(responseBytes.toString('utf8'))
        console.log(`${name}: HTTP 200, cosine similarity ${cosineSimilarity}`)
      } else {
        failures++
        console.error(`${name}: HTTP ${response.status}. The response was saved; the run continues.`)
      }
    } catch (error) {
      failures++
      entry.error = String(error.message ?? error)
      console.error(`${name}: no response (${entry.error}). The error was saved; the run continues.`)
    }
    saveRecord()
  }
}

record.modelAfter = ollamaModel()
record.ollamaPs = command('docker', ['compose', 'exec', '-T', 'ollama', 'ollama', 'ps'])
record.finishedAt = new Date().toISOString()
record.failures = failures
saveRecord()
console.log(`Saved in ${output} (${failures} failed case(s))`)
process.exit(failures === 0 ? 0 : 1)
