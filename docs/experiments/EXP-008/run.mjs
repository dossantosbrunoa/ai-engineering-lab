// EXP-008 step 2: sends the frozen plan (requests.json) to the reviewed LAB-008 endpoint, one request at a time, in
// the fixed order, after one warm-up request recorded separately (raw/warmup.json, excluded from the findings). It
// stops before the measured runs if the installed model is not the expected artifact. Every answer is kept as
// returned, errors included, with its HTTP status and wall time; earlier raw files are never overwritten.
// Usage (from the repository root, with the lab running): node docs/experiments/EXP-008/run.mjs [base URL]
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import os from 'node:os'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const url = (process.argv[2] ?? 'http://127.0.0.1:8080').replace(/\/$/, '') + '/api/labs/language-model-inference/run'
const sha256 = (text) => createHash('sha256').update(Buffer.from(text.replace(/\r\n/g, '\n'))).digest('hex')

const manifest = JSON.parse(readFileSync(join(here, 'manifest.json'), 'utf8'))
const fixtureText = readFileSync(join(here, 'fixture.json'), 'utf8')
const requestsText = readFileSync(join(here, 'requests.json'), 'utf8')
if (sha256(fixtureText) !== manifest.fixture.sha256) throw new Error('fixture.json changed after the freeze.')
if (sha256(requestsText) !== manifest.requests.sha256) throw new Error('requests.json changed after the freeze.')
const fixture = JSON.parse(fixtureText)
const { requests } = JSON.parse(requestsText)

// The server's budget is 300 s (nginx waits 330 s), so the client waits a little longer and never cuts a run short.
async function post(body) {
  const started = performance.now()
  try {
    const response = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
      signal: AbortSignal.timeout(360_000),
    })
    const text = await response.text()
    let json = null
    try { json = JSON.parse(text) } catch { json = { unparsedBody: text } }
    return { status: response.status, wallMs: Math.round(performance.now() - started), body: json }
  } catch (error) {
    return { status: null, wallMs: Math.round(performance.now() - started), clientError: String(error) }
  }
}

mkdirSync(join(here, 'raw'), { recursive: true })
const out = (name) => {
  const path = join(here, 'raw', name)
  if (existsSync(path)) throw new Error(`raw/${name} already exists: earlier runs are never overwritten.`)
  return path
}
const warmupPath = out('warmup.json')
const runsPath = out('runs.json')

const host = {
  platform: `${os.type()} ${os.release()} (${os.arch()})`,
  cpu: os.cpus()[0]?.model ?? 'unknown',
  logicalCpus: os.cpus().length,
  totalMemoryGiB: Math.round((os.totalmem() / 2 ** 30) * 10) / 10,
  node: process.version,
}

const warmup = { startedAt: new Date().toISOString(), request: fixture.warmup, ...(await post(fixture.warmup)) }
writeFileSync(warmupPath, JSON.stringify({ host, ...warmup }, null, 2) + '\n')
process.stdout.write(`warm-up: HTTP ${warmup.status}, ${warmup.wallMs} ms\n`)
if (warmup.status !== 200) throw new Error('The warm-up failed; see raw/warmup.json.')
const model = warmup.body.model
if (model.tag !== fixture.expectedModel.tag || !model.validated)
  throw new Error(`Unexpected model ${model.tag} (${model.digest}); the protocol stops here.`)

const startedAt = new Date().toISOString()
const results = []
for (const planned of requests) {
  const answer = await post(planned.request)
  results.push({ ...planned, startedAt: new Date(Date.now() - answer.wallMs).toISOString(), ...answer })
  process.stdout.write(`${planned.id.padEnd(44)} HTTP ${answer.status} ${answer.wallMs} ms\n`)
  // Written after every request, so an interruption keeps what was already measured.
  writeFileSync(runsPath, JSON.stringify({ startedAt, manifest, host, url, model, results }, null, 2) + '\n')
}
writeFileSync(runsPath, JSON.stringify({ startedAt, finishedAt: new Date().toISOString(), manifest, host, url, model, results }, null, 2) + '\n')
process.stdout.write(`Done: raw/warmup.json and raw/runs.json (${results.length} requests).\n`)
