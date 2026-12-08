// EXP-006 runner: searches every example of datasets/hybrid-search/evaluation_queries.json through the LAB-005 API,
// with K = 5 and K = 10, in two runs (run 1 for all searches, then run 2). It writes only IDs, positions, scores,
// distances, subjects, measures and times: no Wikipedia text and no search text beyond the committed example file.
// Usage (from the repository root, with the lab loaded): node docs/experiments/EXP-006/run.mjs [base URL]
import { createHash } from 'node:crypto'
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '..', '..', '..')
const base = (process.argv[2] ?? 'http://127.0.0.1:8080').replace(/\/$/, '') + '/api/labs/hybrid-search/'
const examplesPath = join(root, 'datasets', 'hybrid-search', 'evaluation_queries.json')
const examplesBytes = readFileSync(examplesPath)
const examples = JSON.parse(examplesBytes.toString('utf8')).examples
const ks = [5, 10]

async function post(path, body) {
  const response = await fetch(base + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })
  const json = await response.json()
  if (!response.ok) throw new Error(`${path}: HTTP ${response.status} ${JSON.stringify(json.errors ?? json)}`)
  return json
}

const status = await post('status', {})
if (status.collection.storedCount !== status.collection.expectedCount) throw new Error('The collection is not fully loaded.')
if (status.examplesUnavailable) throw new Error(`Examples unavailable: ${status.examplesUnavailable}`)

const compact = (response) => ({
  k: response.k,
  passages: response.passages,
  settings: response.settings,
  queryProfile: response.queryProfile,
  lexical: {
    searchWordCount: response.lexical.searchWords.length,
    notInCollectionCount: response.lexical.notInCollection.length,
    results: response.lexical.results.map((r) => ({ rank: r.rank, sourceId: r.sourceId, theme: r.source.theme, language: r.source.language, score: r.score })),
  },
  vector: { results: response.vector.results.map((r) => ({ rank: r.rank, sourceId: r.sourceId, theme: r.source.theme, language: r.source.language, distance: r.distance })) },
  hybrid: {
    results: response.hybrid.results.map((r) => ({
      rank: r.rank, sourceId: r.sourceId, theme: r.source.theme, language: r.source.language, rrfScore: r.rrfScore, lexicalRank: r.lexicalRank ?? null, vectorRank: r.vectorRank ?? null,
    })),
  },
  evaluation: response.evaluation,
  examplesUnavailable: response.examplesUnavailable ?? null,
  timings: response.timings,
})

mkdirSync(join(here, 'raw'), { recursive: true })
for (const run of [1, 2]) {
  const started = new Date().toISOString()
  const searches = []
  for (const example of examples) {
    for (const k of ks) {
      const response = await post('search', { text: example.text, k })
      if (!response.evaluation || response.evaluation.exampleId !== example.id) throw new Error(`${example.id}: no evaluation for an unedited example`)
      searches.push({ exampleId: example.id, language: example.language, category: example.category, ...compact(response) })
      process.stdout.write(`run ${run} ${example.id} K=${k}\n`)
    }
  }
  const output = {
    experiment: 'EXP-006',
    run,
    started,
    finished: new Date().toISOString(),
    baseUrl: base,
    exampleFileSha256: createHash('sha256').update(examplesBytes.toString('utf8').replaceAll('\r\n', '\n')).digest('hex'),
    collection: status.collection,
    corpus: { count: status.corpus.count, sha256: status.corpus.sha256, source: status.corpus.source, snapshot: status.corpus.snapshot, revision: status.corpus.revision },
    model: status.model,
    searches,
  }
  writeFileSync(join(here, 'raw', `run-${run}.json`), JSON.stringify(output, null, 2) + '\n')
}
