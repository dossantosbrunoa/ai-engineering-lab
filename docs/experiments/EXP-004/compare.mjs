// EXP-004: checks the saved responses of two runs and applies the protocol's decision rules. It only reads the
// saved files and writes comparison.json; it never calls the API.
//
// Usage (from the repository root):
//   node docs/experiments/EXP-004/compare.mjs docs/experiments/EXP-004/run-1 docs/experiments/EXP-004/run-2 <output.json>
import { readFileSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'

const model = 'embeddinggemma:300m-qat-q4_0'
const dimensions = 768
// The protocol's margin: differences within it are inconclusive, and API scores must match the recomputed ones.
const margin = 0.00001

const [runA, runB, outputPath] = process.argv.slice(2)
if (!runA || !runB || !outputPath) {
  console.error('Usage: node docs/experiments/EXP-004/compare.mjs <run folder> <run folder> <output.json>')
  process.exit(2)
}

// cos(A, B) = dot(A, B) / (norm(A) * norm(B)), in JavaScript numbers (double precision).
const norm = (vector) => Math.sqrt(vector.reduce((sum, value) => sum + value * value, 0))
const cosine = (a, b) => a.reduce((sum, value, i) => sum + value * b[i], 0) / (norm(a) * norm(b))
const maxAbsDifference = (a, b) => Math.max(...a.map((value, i) => Math.abs(value - b[i])))
const verdict = (difference) => (difference > margin ? 'supported' : difference < -margin ? 'contradicted' : 'inconclusive')

const problems = []
function loadRun(folder) {
  const record = JSON.parse(readFileSync(join(resolve(folder), 'run.json'), 'utf8'))
  const cases = new Map()
  for (const entry of record.cases) {
    const name = `${entry.locale}-${entry.case}`
    const request = JSON.parse(readFileSync(join(resolve(folder), `request-${name}.json`), 'utf8'))
    if (entry.httpStatus !== 200) {
      problems.push(`${folder} ${name}: HTTP ${entry.httpStatus ?? 'none'}`)
      continue
    }
    const response = JSON.parse(readFileSync(join(resolve(folder), `response-${name}.json`), 'utf8'))
    const { embeddingA: a, embeddingB: b } = response
    const check = (condition, message) => condition || problems.push(`${folder} ${name}: ${message}`)
    check(response.model === model, `model ${response.model}`)
    check(response.dimensions === dimensions && a.length === dimensions && b.length === dimensions, 'dimensions')
    check([...a, ...b].every(Number.isFinite), 'non-finite value')
    check(norm(a) > 0 && norm(b) > 0, 'zero vector')
    const recomputed = cosine(a, b)
    check(Math.abs(recomputed - response.cosineSimilarity) <= margin, `API ${response.cosineSimilarity} vs recomputed ${recomputed}`)
    cases.set(name, { ...entry, request, a, b, api: response.cosineSimilarity, recomputed, normA: norm(a), normB: norm(b) })
  }
  return { folder, record, cases }
}

const runs = [loadRun(runA), loadRun(runB)]

// Input order: the same text must get the same vector wherever it is sent, as text A or as text B. A swapped
// pair would give a large difference here.
const byText = new Map()
for (const run of runs) {
  for (const [name, item] of run.cases) {
    for (const [text, vector, side] of [[item.request.textA, item.a, 'A'], [item.request.textB, item.b, 'B']]) {
      if (!byText.has(text)) byText.set(text, [])
      byText.get(text).push({ run: run.folder, case: name, side, vector })
    }
  }
}
const sameTextChecks = [...byText].map(([text, seen]) => ({
  text,
  occurrences: seen.map(({ run, case: name, side }) => `${run}:${name}:${side}`),
  maxAbsDifference: Math.max(0, ...seen.slice(1).map(({ vector }) => maxAbsDifference(seen[0].vector, vector))),
}))
for (const check of sameTextChecks) {
  if (check.maxAbsDifference > margin) problems.push(`text "${check.text}": vectors differ by ${check.maxAbsDifference}`)
}

const score = (run, locale, id) => run.cases.get(`${locale}-${id}`)?.api
const comparisons = []
const compare = (hypothesis, locale, higher, lower) => {
  for (const run of runs) {
    const difference = score(run, locale, higher) - score(run, locale, lower)
    comparisons.push({ hypothesis, run: run.folder, locale, higher, lower, scoreHigher: score(run, locale, higher), scoreLower: score(run, locale, lower), difference, result: verdict(difference) })
  }
}
const identity = []
for (const locale of ['pt-BR', 'en-US']) {
  for (const run of runs) {
    const value = score(run, locale, 'identical')
    identity.push({ run: run.folder, locale, score: value, deviationFrom1: Math.abs(1 - value), result: Math.abs(1 - value) <= margin ? 'supported' : 'contradicted' })
  }
  compare('H2', locale, 'related-word', 'unrelated')
  compare('H2', locale, 'animal', 'unrelated')
  compare('H3', locale, 'multilingual', 'unrelated')
}
const summarize = (results) =>
  results.every((item) => item.result === 'supported') ? 'supported'
    : results.every((item) => item.result === 'contradicted') ? 'contradicted'
      : results.some((item) => item.result === 'contradicted') ? 'mixed' : 'inconclusive'

const caseNames = [...runs[0].cases.keys()]
const repeatability = caseNames.map((name) => {
  const [first, second] = runs.map((run) => run.cases.get(name))
  return {
    case: name,
    textA: first.request.textA,
    textB: first.request.textB,
    run1: first.api,
    run2: second?.api ?? null,
    recomputedRun1: first.recomputed,
    absScoreDifference: second ? Math.abs(first.api - second.api) : null,
    maxAbsVectorDifference: second ? Math.max(maxAbsDifference(first.a, second.a), maxAbsDifference(first.b, second.b)) : null,
    normA: first.normA,
    normB: first.normB,
  }
})

const result = {
  experiment: 'EXP-004',
  runs: runs.map(({ folder, record }) => ({ folder, startedAt: record.startedAt, finishedAt: record.finishedAt, cases: record.cases.length, failures: record.failures, modelDigestBefore: record.modelBefore?.digest, modelDigestAfter: record.modelAfter?.digest })),
  margin,
  contractProblems: problems,
  hypotheses: {
    H1: { result: summarize(identity), checks: identity },
    H2: { result: summarize(comparisons.filter((item) => item.hypothesis === 'H2')), checks: comparisons.filter((item) => item.hypothesis === 'H2') },
    H3: { result: summarize(comparisons.filter((item) => item.hypothesis === 'H3')), checks: comparisons.filter((item) => item.hypothesis === 'H3') },
  },
  repeatability: {
    maxAbsScoreDifference: Math.max(...repeatability.map((item) => item.absScoreDifference ?? Infinity)),
    maxAbsVectorDifference: Math.max(...repeatability.map((item) => item.maxAbsVectorDifference ?? Infinity)),
  },
  sameTextVectors: { maxAbsDifference: Math.max(...sameTextChecks.map((item) => item.maxAbsDifference)), texts: sameTextChecks.length },
  cases: repeatability,
}
writeFileSync(resolve(outputPath), JSON.stringify(result, null, 2) + '\n')

console.log(`Contract problems: ${problems.length}`)
for (const problem of problems) console.log(`  ${problem}`)
for (const [id, hypothesis] of Object.entries(result.hypotheses)) console.log(`${id}: ${hypothesis.result}`)
console.log(`Max |score run1 - run2|: ${result.repeatability.maxAbsScoreDifference}; max |vector difference|: ${result.repeatability.maxAbsVectorDifference}`)
console.log(`Same text, max vector difference across cases and runs: ${result.sameTextVectors.maxAbsDifference} (${result.sameTextVectors.texts} texts)`)
process.exit(problems.length === 0 ? 0 : 1)
