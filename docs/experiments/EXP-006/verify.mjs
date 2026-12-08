// EXP-006 verification and analysis. Reads raw/run-1.json and raw/run-2.json, the committed example file and the local
// corpus (only to map passage IDs to their subject; the corpus is never copied). It recomputes the three measures from
// the returned lists, compares them with the API's values, compares the two runs, counts passages of other subjects and
// evaluates H1-H4 as written in EXP-006-hybrid-search.md. Writes summary.json.
// Usage (from the repository root): node docs/experiments/EXP-006/verify.mjs
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '..', '..', '..')
const runs = [1, 2].map((run) => JSON.parse(readFileSync(join(here, 'raw', `run-${run}.json`), 'utf8')))
const examples = JSON.parse(readFileSync(join(root, 'datasets', 'hybrid-search', 'evaluation_queries.json'), 'utf8')).examples
const themeOf = new Map(
  readFileSync(join(root, 'datasets', 'hybrid-search', 'corpus.jsonl'), 'utf8')
    .split('\n')
    .filter((line) => line.trim() !== '')
    .map((line) => JSON.parse(line))
    .map((record) => [record.id, record.theme]),
)
const methods = ['lexical', 'vector', 'hybrid']
const problems = []

// Each example's subject: the subject of its judged passages (none for the examples with no relevant passage).
const subjectOf = new Map(
  examples.map((example) => {
    const themes = [...new Set(example.judgments.map((judgment) => themeOf.get(judgment.source_id)))]
    if (themes.some((theme) => theme === undefined)) problems.push(`${example.id}: a judged passage is not in the corpus`)
    if (themes.length > 1) problems.push(`${example.id}: judged passages from several subjects (${themes.join(', ')})`)
    return [example.id, themes[0] ?? null]
  }),
)

function measures(list, example, k) {
  const relevant = new Set(example.judgments.filter((judgment) => judgment.grade === 2).map((judgment) => judgment.source_id))
  const top = list.slice(0, k).map((item) => item.sourceId)
  const hits = top.filter((id) => relevant.has(id)).length
  const first = top.findIndex((id) => relevant.has(id))
  return {
    precision: hits / k,
    recall: relevant.size === 0 ? null : hits / relevant.size,
    reciprocalRank: relevant.size === 0 ? null : first < 0 ? 0 : 1 / (first + 1),
  }
}

const close = (a, b) => (a === null || b === null ? a === b : Math.abs(a - b) <= 1e-12)
const byKey = (run) => new Map(run.searches.map((search) => [`${search.exampleId}|${search.k}`, search]))
const [first, second] = runs.map(byKey)
const records = []

for (const example of examples) {
  for (const k of [5, 10]) {
    const key = `${example.id}|${k}`
    const a = first.get(key)
    const b = second.get(key)
    if (!a || !b) {
      problems.push(`${key}: missing in a run`)
      continue
    }
    const subject = subjectOf.get(example.id)
    const record = { exampleId: example.id, language: example.language, category: example.category, k, subject, relevantCount: example.judgments.filter((j) => j.grade === 2).length, methods: {} }
    for (const method of methods) {
      const computed = measures(a[method].results, example, k)
      const api = a.evaluation.measures.find((measure) => measure.method === method)
      for (const name of ['precision', 'recall', 'reciprocalRank']) {
        if (!close(computed[name], api[name])) problems.push(`${key} ${method} ${name}: API ${api[name]}, recomputed ${computed[name]}`)
      }
      // Repeatability: the same list (source IDs in order) and the same measures in run 2.
      const sameList = JSON.stringify(a[method].results.map((r) => r.sourceId)) === JSON.stringify(b[method].results.map((r) => r.sourceId))
      const apiB = b.evaluation.measures.find((measure) => measure.method === method)
      const sameMeasures = ['precision', 'recall', 'reciprocalRank'].every((name) => close(api[name], apiB[name]))
      const otherSubject = subject === null ? null : a[method].results.slice(0, k).filter((r) => r.theme !== subject).length
      record.methods[method] = { ...computed, listLength: a[method].results.length, sameListInRun2: sameList, sameMeasuresInRun2: sameMeasures, otherSubject }
    }
    record.timings = [a.timings, b.timings]
    records.push(record)
  }
}

const at = (k) => records.filter((record) => record.k === k)
const judged = (list) => list.filter((record) => record.relevantCount > 0)
const count = (list, test) => list.filter(test).length
const mean = (values) => values.reduce((sum, value) => sum + value, 0) / values.length

// H1: category "exact", K = 10, BM25 reciprocal rank >= vector reciprocal rank in at least 4 of 6.
const exact10 = at(10).filter((record) => record.category === 'exact')
const h1 = { examples: exact10.length, lexicalAtLeastVector: count(exact10, (r) => r.methods.lexical.reciprocalRank >= r.methods.vector.reciprocalRank) }
h1.supported = h1.lexicalAtLeastVector >= 4

// H2: categories "other-words" and "other-language", K = 10, vector recall >= BM25 recall in at least 6 of 10.
const other10 = at(10).filter((record) => record.category === 'other-words' || record.category === 'other-language')
const h2 = { examples: other10.length, vectorAtLeastLexical: count(other10, (r) => r.methods.vector.recall >= r.methods.lexical.recall) }
h2.supported = h2.vectorAtLeastLexical >= 6

// H3: K = 10, examples with relevant passages: mean hybrid recall >= the lower mean; at least one example below the better.
const judged10 = judged(at(10))
const means = Object.fromEntries(methods.map((method) => [method, mean(judged10.map((r) => r.methods[method].recall))]))
const belowBetter = judged10.filter((r) => r.methods.hybrid.recall < Math.max(r.methods.lexical.recall, r.methods.vector.recall)).map((r) => r.exampleId)
const h3 = { examples: judged10.length, meanRecallAt10: means, hybridMeanAtLeastLower: means.hybrid >= Math.min(means.lexical, means.vector), examplesBelowBetter: belowBetter }
h3.supported = h3.hybridMeanAtLeastLower && belowBetter.length >= 1

// H4: every list and measure equal in both runs.
const h4 = {
  searches: records.length,
  listsDiffering: records.flatMap((r) => methods.filter((m) => !r.methods[m].sameListInRun2).map((m) => `${r.exampleId}|${r.k}|${m}`)),
  measuresDiffering: records.flatMap((r) => methods.filter((m) => !r.methods[m].sameMeasuresInRun2).map((m) => `${r.exampleId}|${r.k}|${m}`)),
}
h4.supported = h4.listsDiffering.length === 0 && h4.measuresDiffering.length === 0

// Passages of other subjects among the K (counted as not relevant without having been judged).
const otherSubjects = Object.fromEntries(
  [5, 10].map((k) => [k, Object.fromEntries(methods.map((m) => {
    const list = judged(at(k))
    return [m, { examples: list.length, total: list.reduce((sum, r) => sum + r.methods[m].otherSubject, 0), ofPositions: list.length * k, examplesWithAny: count(list, (r) => r.methods[m].otherSubject > 0) }]
  }))]),
)

// Times: median and range per step over all 80 searches (single observations, not a benchmark).
const timingSteps = ['lexical', 'embedding', 'vector', 'fusion']
const allTimings = records.flatMap((r) => r.timings)
const median = (values) => {
  const sorted = [...values].sort((x, y) => x - y)
  const middle = Math.floor(sorted.length / 2)
  return sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2
}
const timings = Object.fromEntries(timingSteps.map((step) => {
  const values = allTimings.map((t) => t[step])
  return [step, { searches: values.length, median: median(values), min: Math.min(...values), max: Math.max(...values) }]
}))

const summary = { problems, hypotheses: { h1, h2, h3, h4 }, otherSubjects, timings, records }
writeFileSync(join(here, 'summary.json'), JSON.stringify(summary, null, 2) + '\n')

const f = (value) => (value === null ? 'n/a' : Number.isInteger(value) ? String(value) : value.toFixed(4))
console.log(`problems: ${problems.length}`)
problems.forEach((problem) => console.log('  ' + problem))
console.log(JSON.stringify({ h1, h2, h3: { ...h3 }, h4 }, null, 1))
console.log('other subjects:', JSON.stringify(otherSubjects))
console.log('timings:', JSON.stringify(timings))
for (const k of [5, 10]) {
  console.log(`\nK = ${k}\n| Example | Lang | Category | R | Lexical P/R/RR | Vector P/R/RR | Hybrid P/R/RR | Other subject L/V/H |`)
  for (const r of at(k)) {
    const m = (name) => `${f(r.methods[name].precision)} / ${f(r.methods[name].recall)} / ${f(r.methods[name].reciprocalRank)}`
    console.log(`| ${r.exampleId} | ${r.language} | ${r.category} | ${r.relevantCount} | ${m('lexical')} | ${m('vector')} | ${m('hybrid')} | ${methods.map((x) => r.methods[x].otherSubject ?? 'n/a').join(' / ')} |`)
  }
}
