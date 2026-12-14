// EXP-007 step 3: reads raw/run-1.json and raw/run-2.json and writes summary.json: per case and state, the cosine,
// exact identity and largest difference returned by the API, and the checks of H1 to H4. It calculates nothing about
// vectors itself: every number comes from the API responses.
// Usage (from the repository root): node docs/experiments/EXP-007/verify.mjs
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { isDeepStrictEqual } from 'node:util'

const here = dirname(fileURLToPath(import.meta.url))
const runs = [1, 2].map((n) => JSON.parse(readFileSync(join(here, 'raw', `run-${n}.json`), 'utf8')))

const failures = []
for (const run of runs)
  for (const r of run.results) {
    if (r.compareRows.status !== 200) failures.push(`run ${run.run} ${r.caseId} compare-rows HTTP ${r.compareRows.status}`)
    if (r.runLayers && r.runLayers.status !== 200) failures.push(`run ${run.run} ${r.caseId} run-layers HTTP ${r.runLayers.status}`)
  }

// H4 (repeatability): every response body of run 2 equals run 1 exactly (timings are outside the bodies).
const repeatability = runs[0].results.map((r, i) => {
  const s = runs[1].results[i]
  return {
    caseId: r.caseId,
    rowsEqual: isDeepStrictEqual(r.compareRows.body, s.compareRows.body),
    layersEqual: r.runLayers ? isDeepStrictEqual(r.runLayers.body, s.runLayers.body) : null,
  }
})

const cases = runs[0].results.map((r) => {
  const rows = r.compareRows.body
  const layers = r.runLayers?.body ?? null
  const states = layers?.states ?? []
  const after = states.filter((s) => s.state >= 1)
  return {
    caseId: r.caseId,
    group: r.group,
    tokenA: rows.tokenA,
    tokenB: rows.tokenB,
    reference: layers?.reference ?? null,
    rows: { exactlyIdentical: rows.exactlyIdentical, cosine: rows.cosine, maxAbsDifference: rows.maxAbsDifference },
    states: states.map((s) => ({ state: s.state, cosine: s.cosine, exactlyIdentical: s.exactlyIdentical, maxAbsDifference: s.maxAbsDifference, referenceCosine: s.referenceCosine })),
    identicalAfterLayers: layers ? after.filter((s) => s.exactlyIdentical).map((s) => s.state) : null,
    lowestCosineAfterLayers: layers ? Math.min(...after.map((s) => s.cosine)) : null,
  }
})

const group = (g) => cases.filter((c) => c.group === g)
const sameId = cases.filter((c) => c.tokenA.id === c.tokenB.id)
const checks = {
  H1_sameIdRowsIdentical: {
    description: 'Every case with the same ID (any position or sentence) has exactly identical table rows, in compare-rows and in state 0.',
    cases: sameId.map((c) => c.caseId),
    holds: sameId.every((c) => c.rows.exactlyIdentical && (c.states.length === 0 || c.states[0].exactlyIdentical)),
  },
  H2_changedPrefixChangesALayer: {
    description: 'Each changed-prefix case (same ID and position, different tokens before) has at least one state 1 to 8 that is not exactly identical.',
    perCase: group('changed-prefix').map((c) => ({ caseId: c.caseId, changed: c.identicalAfterLayers.length < 8, identicalStates: c.identicalAfterLayers, lowestCosine: c.lowestCosineAfterLayers })),
  },
  H3_changedSuffixIdenticalEverywhere: {
    description: 'Each changed-suffix case is exactly identical in every state 0 to 8.',
    perCase: group('changed-suffix').map((c) => ({ caseId: c.caseId, holds: c.states.length === 9 && c.states.every((s) => s.exactlyIdentical) })),
  },
  H4_identicalInputs: {
    description: 'Each identical-input case is exactly identical in every state, and run 2 returns exactly the same bodies as run 1.',
    perCase: group('identical').map((c) => ({ caseId: c.caseId, holds: c.states.length === 9 && c.states.every((s) => s.exactlyIdentical) })),
    allBodiesEqualAcrossRuns: repeatability.every((r) => r.rowsEqual && r.layersEqual !== false),
  },
  differentTokens: {
    description: 'Different IDs read different rows (descriptive).',
    perCase: group('different-token').map((c) => ({ caseId: c.caseId, ids: [c.tokenA.id, c.tokenB.id], exactlyIdentical: c.rows.exactlyIdentical, cosine: c.rows.cosine })),
  },
}
for (const p of checks.H2_changedPrefixChangesALayer.perCase) p.holds = p.changed

const summary = { generatedFrom: ['raw/run-1.json', 'raw/run-2.json'], failures, repeatability, checks, cases }
writeFileSync(join(here, 'summary.json'), JSON.stringify(summary, null, 2) + '\n')

const fmt = (v) => (v === null ? 'null' : v.toFixed(6))
process.stdout.write(`failures: ${failures.length}\n`)
process.stdout.write(`H1 rows identical for same ID: ${checks.H1_sameIdRowsIdentical.holds}\n`)
for (const p of checks.H2_changedPrefixChangesALayer.perCase) process.stdout.write(`H2 ${p.caseId}: changed=${p.changed} identicalStates=[${p.identicalStates}] lowestCosine=${fmt(p.lowestCosine)}\n`)
for (const p of checks.H3_changedSuffixIdenticalEverywhere.perCase) process.stdout.write(`H3 ${p.caseId}: ${p.holds}\n`)
for (const p of checks.H4_identicalInputs.perCase) process.stdout.write(`H4 ${p.caseId}: ${p.holds}\n`)
process.stdout.write(`H4 run 1 = run 2 (all bodies): ${checks.H4_identicalInputs.allBodiesEqualAcrossRuns}\n`)
for (const p of checks.differentTokens.perCase) process.stdout.write(`D ${p.caseId}: ids=${p.ids} identical=${p.exactlyIdentical} cosine=${fmt(p.cosine)}\n`)
process.stdout.write('\ncase     state: cosine (exactly identical = *) | reference cosine\n')
for (const c of cases.filter((c) => c.states.length))
  process.stdout.write(`${c.caseId.padEnd(7)} A@${c.tokenA.position} B@${c.tokenB.position} ref=${c.reference ? `${JSON.stringify(c.reference.value)}@${c.reference.position}` : 'none'}\n  ${c.states.map((s) => `${s.state}:${fmt(s.cosine)}${s.exactlyIdentical ? '*' : ''}`).join(' ')}\n  ref ${c.states.map((s) => `${s.state}:${fmt(s.referenceCosine)}`).join(' ')}\n`)
