// EXP-007 step 2: runs every valid case of the frozen fixture through the LAB-007 API, twice (run 1 for all cases,
// then run 2). One warm-up /run-layers request, recorded separately in raw/warmup.json, loads the model first.
// It writes the API responses as returned (IDs, positions, the 8 + 3 row numbers, cosines, identity flags, largest
// differences) plus the wall time of each request. It refuses to run if manifest.json does not match the files, and
// never overwrites an earlier run.
// Usage (from the repository root, with the lab running): node docs/experiments/EXP-007/run.mjs [base URL]
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const base = (process.argv[2] ?? 'http://127.0.0.1:8080').replace(/\/$/, '') + '/api/labs/token-embeddings/'
// Line endings are normalized first, so a Git checkout with CRLF conversion keeps the same hash.
const sha256 = (bytes) => createHash('sha256').update(Buffer.from(bytes.toString('utf8').replace(/\r\n/g, '\n'))).digest('hex')

const manifest = JSON.parse(readFileSync(join(here, 'manifest.json'), 'utf8'))
const fixtureBytes = readFileSync(join(here, 'fixture.json'))
const resolvedBytes = readFileSync(join(here, 'resolved.json'))
if (sha256(fixtureBytes) !== manifest.fixture.sha256) throw new Error('fixture.json changed after the freeze.')
if (sha256(resolvedBytes) !== manifest.resolved.sha256) throw new Error('resolved.json changed after the freeze.')
const cases = JSON.parse(resolvedBytes.toString('utf8')).cases.filter((c) => c.valid)

async function post(path, body) {
  const started = performance.now()
  const response = await fetch(base + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })
  const json = await response.json()
  return { status: response.status, wallMs: Math.round(performance.now() - started), body: json }
}

const selection = (c) => ({ textA: c.a.text, textB: c.b.text, positionA: c.a.target.position, positionB: c.b.target.position })

mkdirSync(join(here, 'raw'), { recursive: true })
const out = (name) => {
  const path = join(here, 'raw', name)
  if (existsSync(path)) throw new Error(`raw/${name} already exists: earlier runs are never overwritten.`)
  return path
}
const warmupPath = out('warmup.json')
const runPaths = [out('run-1.json'), out('run-2.json')]

const warmCase = cases.find((c) => c.id === 'EN-I1')
const warmup = { startedAt: new Date().toISOString(), caseId: warmCase.id, ...(await post('run-layers', selection(warmCase))) }
writeFileSync(warmupPath, JSON.stringify(warmup, null, 2) + '\n')
process.stdout.write(`warm-up ${warmCase.id}: HTTP ${warmup.status}, ${warmup.wallMs} ms\n`)
if (warmup.status !== 200) throw new Error('The warm-up failed; see raw/warmup.json.')

for (const [index, path] of runPaths.entries()) {
  const run = index + 1
  const startedAt = new Date().toISOString()
  const results = []
  for (const c of cases) {
    const rows = await post('compare-rows', selection(c))
    const layers = c.kind === 'layers' ? await post('run-layers', selection(c)) : null
    results.push({ caseId: c.id, group: c.group, compareRows: rows, runLayers: layers })
    process.stdout.write(`run ${run} ${c.id.padEnd(7)} rows ${rows.status} ${rows.wallMs} ms${layers ? `, layers ${layers.status} ${layers.wallMs} ms` : ''}\n`)
  }
  writeFileSync(path, JSON.stringify({ run, startedAt, finishedAt: new Date().toISOString(), manifest, results }, null, 2) + '\n')
}
process.stdout.write('Done: raw/warmup.json, raw/run-1.json, raw/run-2.json.\n')
