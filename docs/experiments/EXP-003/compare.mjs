// EXP-003: checks the hypotheses in one run folder and compares two run folders, using the saved raw responses.
// It never changes the run folders. Weights are compared with an absolute tolerance of 1e-10; everything else
// (vocabulary order, counts, document frequencies, metrics) must be exactly equal.
//
// Usage (from the repository root):
//   node docs/experiments/EXP-003/compare.mjs <run folder 1> <run folder 2> <new output file>
import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'

const tolerance = 1e-10
const cases = ['a1', 'a2', 'a3', 'b1', 'b2']
const [first, second, outputArgument] = process.argv.slice(2)
if (!first || !second || !outputArgument) {
  console.error('Usage: node docs/experiments/EXP-003/compare.mjs <run folder 1> <run folder 2> <new output file>')
  process.exit(2)
}
const output = resolve(outputArgument)
if (existsSync(output)) {
  console.error(`The output file already exists: ${output}. Choose a new file.`)
  process.exit(2)
}

const sha256 = (bytes) => createHash('sha256').update(bytes).digest('hex')
function load(folder) {
  const run = {}
  for (const id of cases) {
    const responseBytes = readFileSync(join(folder, `response-${id}.json`))
    const requestBytes = readFileSync(join(folder, `request-${id}.json`))
    run[id] = { requestBytes, responseBytes, request: JSON.parse(requestBytes), response: JSON.parse(responseBytes) }
  }
  return run
}

const near = (a, b) => Math.abs(a - b) <= tolerance
const equalExact = (a, b) => JSON.stringify(a) === JSON.stringify(b)
const equalVectors = (a, b) => a.length === b.length && a.every((value, i) => near(value, b[i]))
const position = (response, term) => response.vocabulary.indexOf(term)

function checkHypotheses(run) {
  const { a1, a2, a3, b1, b2 } = Object.fromEntries(cases.map((id) => [id, run[id].response]))
  const checks = []
  const check = (hypothesis, name, passed, details) => checks.push({ hypothesis, name, passed, details })

  // H1: word order.
  check('H1', 'A1: D1 and D2 have equal count vectors', equalExact(a1.vectors[0], a1.vectors[1]), { d1: a1.vectors[0], d2: a1.vectors[1] })
  const differingPairs = a2.vocabulary.filter((_, i) => a2.vectors[0][i] !== a2.vectors[1][i])
  check('H1', 'A2: D1 and D2 have different bigram count vectors', differingPairs.length > 0, { differingTerms: differingPairs })
  check('H1', 'A3: D1 and D2 have equal TF-IDF vectors (tolerance 1e-10)', equalVectors(a3.vectors[0], a3.vectors[1]), { d1: a3.vectors[0], d2: a3.vectors[1] })

  // H2: term weighting.
  check('H2', 'A1 and A3 have the same vocabulary and the same three metrics', equalExact(a1.vocabulary, a3.vocabulary) && equalExact(a1.metrics, a3.metrics), { a1: a1.metrics, a3: a3.metrics })
  const d3 = ['o', 'gato', 'dorme'].map((term) => {
    const p = position(a3, term)
    return { term, tf: a3.termCounts[2][p], df: a3.documentFrequencies[p], idf: a3.inverseDocumentFrequencies[p], weight: a3.vectors[2][p] }
  })
  check('H2', 'A3, D3: o, gato and dorme have the same raw TF', new Set(d3.map((x) => x.tf)).size === 1, d3)
  const [o, gato, dorme] = d3
  check('H2', 'A3, D3: the IDF and weight of dorme differ from those of o and gato', !near(dorme.idf, o.idf) && !near(dorme.idf, gato.idf) && !near(dorme.weight, o.weight) && !near(dorme.weight, gato.weight), d3)
  check('H2', 'A3: o and gato, which are in every document, have IDF 1 (tolerance 1e-10)', near(o.idf, 1) && near(gato.idf, 1) && o.df === 3 && gato.df === 3, { o: o.idf, gato: gato.idf })
  for (const [name, response] of [['A3', a3], ['B2', b2]]) {
    const mismatches = []
    response.vectors.forEach((vector, d) =>
      vector.forEach((weight, p) => {
        const expected = response.termCounts[d][p] * response.inverseDocumentFrequencies[p]
        if (!near(weight, expected)) mismatches.push({ document: d + 1, term: response.vocabulary[p], weight, expected })
      }),
    )
    check('H2', `${name}: every weight equals TF times IDF (tolerance 1e-10)`, mismatches.length === 0, { mismatches })
  }

  // H3: corpus influence.
  check('H3', 'A1/B1 and A3/B2 have the same vocabulary', equalExact(a1.vocabulary, b1.vocabulary) && equalExact(a3.vocabulary, b2.vocabulary), { a1: a1.vocabulary, b1: b1.vocabulary, b2: b2.vocabulary })
  check('H3', 'The raw counts of D1-D3 are the same in A1/B1 and in A3/B2', equalExact(a1.vectors, b1.vectors.slice(0, 3)) && equalExact(a3.termCounts, b2.termCounts.slice(0, 3)), { b1d4: b1.vectors[3] })
  const idfChanges = a3.vocabulary.map((term, p) => ({
    term,
    dfInC: a3.documentFrequencies[p],
    idfInC: a3.inverseDocumentFrequencies[p],
    dfInCPlus: b2.documentFrequencies[p],
    idfInCPlus: b2.inverseDocumentFrequencies[p],
  }))
  check('H3', 'At least one IDF differs between A3 and B2', idfChanges.some((x) => !near(x.idfInC, x.idfInCPlus)), idfChanges)
  const weightChanges = []
  for (let d = 0; d < 3; d++) {
    a3.vocabulary.forEach((term, p) => {
      const before = a3.vectors[d][p]
      const after = b2.vectors[d][p]
      if (before === 0 && after === 0) return
      weightChanges.push({ document: d + 1, term, before, after, change: near(before, after) ? 'unchanged' : after > before ? 'increase' : 'decrease' })
    })
  }
  check('H3', 'At least one weight of an unchanged document (D1-D3) differs between A3 and B2', weightChanges.some((x) => x.change !== 'unchanged'), weightChanges)

  return checks
}

function compareRuns(one, two) {
  return cases.map((id) => {
    const a = one[id].response
    const b = two[id].response
    const weightsEqual = a.vectors.every((vector, d) => equalVectors(vector, b.vectors[d]))
    const idfEqual = a.inverseDocumentFrequencies === null ? b.inverseDocumentFrequencies === null : equalVectors(a.inverseDocumentFrequencies, b.inverseDocumentFrequencies)
    const exact = {
      vocabularyOrder: equalExact(a.vocabulary, b.vocabulary),
      counts: equalExact(a.strategy === 'tfidf' ? a.termCounts : a.vectors, b.strategy === 'tfidf' ? b.termCounts : b.vectors),
      documentFrequencies: equalExact(a.documentFrequencies, b.documentFrequencies),
      metrics: equalExact(a.metrics, b.metrics),
    }
    return {
      case: id,
      requestBytesEqual: one[id].requestBytes.equals(two[id].requestBytes),
      responseBytesEqual: one[id].responseBytes.equals(two[id].responseBytes),
      requestSha256: [sha256(one[id].requestBytes), sha256(two[id].requestBytes)],
      responseSha256: [sha256(one[id].responseBytes), sha256(two[id].responseBytes)],
      ...exact,
      weightsWithinTolerance: weightsEqual,
      idfWithinTolerance: idfEqual,
      repeatable: Object.values(exact).every(Boolean) && weightsEqual && idfEqual,
    }
  })
}

const runOne = load(resolve(first))
const runTwo = load(resolve(second))
const result = {
  comparedAt: new Date().toISOString(),
  runs: [first, second],
  tolerance,
  summary: Object.fromEntries(cases.map((id) => [id, runOne[id].response.metrics])),
  hypotheses: { [first]: checkHypotheses(runOne), [second]: checkHypotheses(runTwo) },
  repeatability: compareRuns(runOne, runTwo),
}
writeFileSync(output, JSON.stringify(result, null, 2) + '\n')

const allChecks = Object.values(result.hypotheses).flat()
for (const c of result.hypotheses[first]) console.log(`${c.passed ? 'PASS' : 'FAIL'}  ${c.hypothesis}  ${c.name}`)
for (const r of result.repeatability) console.log(`${r.repeatable ? 'SAME' : 'DIFF'}  ${r.case}  response bytes equal: ${r.responseBytesEqual}`)
console.log(`Saved in ${output}`)
process.exit(allChecks.every((c) => c.passed) && result.repeatability.every((r) => r.repeatable) ? 0 : 1)
