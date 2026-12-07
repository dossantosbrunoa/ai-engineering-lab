// EXP-005: summarizes the recorded runs per collection size and configuration, and compares two runs of the same
// size. Reads only the result-*.json and run.json files written by run.mjs; it sends nothing.
//
// Usage (from the repository root): node docs/experiments/EXP-005/compare.mjs <output file> <size folder>...
// for example: node docs/experiments/EXP-005/compare.mjs docs/experiments/EXP-005/comparison.json \
//   docs/experiments/EXP-005/size-100 docs/experiments/EXP-005/size-10000
// Each size folder holds run-1 and run-2.
//
// Per configuration and run: the number of requests; how many used the requested method (planMatches); the method
// the database used; the mean, minimum and maximum recall over the queries whose plan matched (exact search has no
// recall); the median of the per-request medians; the 95th percentile (nearest rank) over every timed run; and how
// many requests had a tie at the boundary. Between run-1 and run-2: whether each request returned the same IDs in the
// same order, and the recall differences. Times are of this computer; they are compared only within one run.
import { readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { basename, join, resolve } from 'node:path'

const [outputArgument, ...sizeFolders] = process.argv.slice(2)
if (!outputArgument || sizeFolders.length === 0) {
  console.error('Usage: node docs/experiments/EXP-005/compare.mjs <output file> <size folder>...')
  process.exit(2)
}

const median = (values) => {
  const sorted = [...values].sort((a, b) => a - b)
  const middle = Math.floor(sorted.length / 2)
  return sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2
}
const nearestRank = (values, percentile) => {
  const sorted = [...values].sort((a, b) => a - b)
  return sorted[Math.max(0, Math.ceil((percentile / 100) * sorted.length) - 1)]
}
const round = (value, digits = 4) => (value === null || value === undefined ? null : Number(value.toFixed(digits)))

function readRun(folder) {
  const record = JSON.parse(readFileSync(join(folder, 'run.json'), 'utf8'))
  const results = new Map()
  for (const file of readdirSync(folder).filter((name) => name.startsWith('result-'))) {
    const key = file.slice('result-'.length, -'.json'.length)
    results.set(key, JSON.parse(readFileSync(join(folder, file), 'utf8')))
  }
  return { record, results }
}

function summarize({ record, results }) {
  const byConfiguration = new Map()
  for (const entry of record.requests) {
    const result = results.get(`${entry.query}-${entry.configuration}`)
    if (!result) continue
    const method = result.methods[0]
    const list = byConfiguration.get(entry.configuration) ?? []
    list.push({ query: entry.query, method, records: result.records })
    byConfiguration.set(entry.configuration, list)
  }
  const summary = {}
  for (const [configuration, list] of byConfiguration) {
    const matched = list.filter((item) => item.method.planMatches)
    const recalls = matched.map((item) => item.method.recall).filter((value) => value !== null)
    const used = {}
    for (const item of list) used[item.method.methodUsed] = (used[item.method.methodUsed] ?? 0) + 1
    const timed = list.flatMap((item) => item.method.timedRunsMilliseconds)
    summary[configuration] = {
      requests: list.length,
      records: [...new Set(list.map((item) => item.records))],
      planMatches: matched.length,
      methodUsed: used,
      recall: recalls.length
        ? { mean: round(recalls.reduce((sum, value) => sum + value, 0) / recalls.length), min: round(Math.min(...recalls)), max: round(Math.max(...recalls)), queries: recalls.length }
        : null,
      queriesWithRecallBelow1: recalls.filter((value) => value < 1).length,
      medianOfMediansMs: round(median(list.map((item) => item.method.medianMilliseconds)), 3),
      p95OfTimedRunsMs: round(nearestRank(timed, 95), 3),
      timedRuns: timed.length,
      boundaryTies: list.filter((item) => item.method.boundaryTie).length,
    }
  }
  return summary
}

function compareRuns(first, second) {
  const differences = []
  let sameIds = 0
  let total = 0
  for (const [key, a] of first.results) {
    const b = second.results.get(key)
    if (!b) continue
    total++
    const idsA = a.methods[0].results.map((item) => item.id).join(',')
    const idsB = b.methods[0].results.map((item) => item.id).join(',')
    if (idsA === idsB) sameIds++
    else differences.push({ request: key, recallRun1: a.methods[0].recall, recallRun2: b.methods[0].recall, methodUsedRun1: a.methods[0].methodUsed, methodUsedRun2: b.methods[0].methodUsed })
  }
  return { requestsCompared: total, sameIdsInSameOrder: sameIds, differences }
}

// H4, per query: as the search effort (HNSW) or the lists searched (IVFFlat) grow, does the recall ever go down,
// and does the median time ever go down? Configurations whose plan did not match are left out.
function trends({ record, results }, prefix) {
  const levels = [...new Set(record.requests.map((entry) => entry.configuration).filter((name) => name.startsWith(prefix)))]
    .sort((a, b) => Number(a.slice(prefix.length)) - Number(b.slice(prefix.length)))
  const queries = [...new Set(record.requests.map((entry) => entry.query))]
  let recallDecreases = 0
  let timeDecreases = 0
  for (const query of queries) {
    const methods = levels.map((level) => results.get(`${query}-${level}`)?.methods[0]).filter((method) => method?.planMatches)
    if (methods.some((method, index) => index > 0 && method.recall < methods[index - 1].recall)) recallDecreases++
    if (methods.some((method, index) => index > 0 && method.medianMilliseconds < methods[index - 1].medianMilliseconds)) timeDecreases++
  }
  return { levels, queries: queries.length, queriesWhereRecallDecreasesAtSomeStep: recallDecreases, queriesWhereMedianTimeDecreasesAtSomeStep: timeDecreases }
}

const output = { experiment: 'EXP-005', generatedAt: new Date().toISOString(), sizes: {} }
for (const folder of sizeFolders.map((value) => resolve(value))) {
  const run1 = readRun(join(folder, 'run-1'))
  const run2 = readRun(join(folder, 'run-2'))
  output.sizes[basename(folder)] = {
    records: run1.record.statusBefore.seedRecordsInTarget,
    corpusSha256: run1.record.statusBefore.corpus.sha256,
    modelDigest: run1.record.statusBefore.storedModelDigest,
    indexes: run1.record.statusBefore.indexes,
    run1: summarize(run1),
    run2: summarize(run2),
    run1VersusRun2: compareRuns(run1, run2),
    trends: Object.fromEntries(
      [['run1', run1], ['run2', run2]].map(([name, data]) => [name, { hnsw: trends(data, 'hnsw-ef'), ivfflat: trends(data, 'ivfflat-p') }]),
    ),
  }
}
writeFileSync(resolve(outputArgument), JSON.stringify(output, null, 2) + '\n')

for (const [size, data] of Object.entries(output.sizes)) {
  console.log(`\n${size} (${data.records} records)`)
  console.log('configuration | run | plan ok | used | recall mean (min-max) | <1 | median ms | p95 ms | ties')
  for (const run of ['run1', 'run2']) {
    for (const [configuration, row] of Object.entries(data[run])) {
      const recall = row.recall ? `${row.recall.mean} (${row.recall.min}-${row.recall.max})` : '-'
      console.log(`${configuration} | ${run} | ${row.planMatches}/${row.requests} | ${JSON.stringify(row.methodUsed)} | ${recall} | ${row.queriesWithRecallBelow1} | ${row.medianOfMediansMs} | ${row.p95OfTimedRunsMs} | ${row.boundaryTies}`)
    }
  }
  console.log(`run-1 vs run-2: ${data.run1VersusRun2.sameIdsInSameOrder}/${data.run1VersusRun2.requestsCompared} requests with the same IDs in the same order`)
  console.log(`trends: ${JSON.stringify(data.trends)}`)
}
