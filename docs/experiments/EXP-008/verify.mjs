// EXP-008 step 3: reads raw/runs.json and computes the metrics of the protocol for H1-H4, without calling the model.
// It recomputes every probability from the reported log probability (never renormalized), uses only steps without
// warnings for comparisons, and writes summary.json. It never changes the raw files.
// Usage (from the repository root): node docs/experiments/EXP-008/verify.mjs
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const fixture = JSON.parse(readFileSync(join(here, 'fixture.json'), 'utf8'))
const raw = JSON.parse(readFileSync(join(here, 'raw', 'runs.json'), 'utf8'))
const { descriptiveProbabilityChange: changeTolerance, greedyTie } = fixture.tolerances
const results = raw.results
const ok = results.filter((r) => r.status === 200)
const find = (prompt, label) => results.find((r) => r.prompt === prompt && r.label === label)
const usable = (step) => step && step.warnings.length === 0

// ---- Validation of the reported numbers (range, remainder, the backend's arithmetic) ----
const validation = { steps: 0, stepsWithWarnings: 0, probabilityMismatches: 0, remainderMismatches: 0, outOfRange: 0, traceWarnings: [] }
for (const r of ok) {
  if (r.body.traceWarnings.length > 0) validation.traceWarnings.push({ id: r.id, warnings: r.body.traceWarnings })
  for (const step of r.body.steps) {
    validation.steps++
    if (step.warnings.length > 0) validation.stepsWithWarnings++
    const values = [step, ...step.candidates]
    for (const v of values) {
      if (Math.abs(Math.exp(v.logProbability) - v.probability) > 1e-12) validation.probabilityMismatches++
      if (v.probability < 0 || v.probability > 1) validation.outOfRange++
    }
    if (step.otherProbability !== null) {
      const rest = 1 - step.candidates.reduce((sum, c) => sum + Math.exp(c.logProbability), 0)
      if (Math.abs(Math.max(rest, 0) - step.otherProbability) > 1e-9) validation.remainderMismatches++
    }
  }
}

// ---- Comparing two candidate lists (H1 and H4) ----
// Missing candidates are unknown, not zero, so probability differences are computed for shared candidates only.
function compare(x, y) {
  const a = x.candidates.map((c) => [c.text, c.probability])
  const b = y.candidates.map((c) => [c.text, c.probability])
  const mapB = new Map(b)
  const shared = a.filter(([text]) => mapB.has(text)).map(([text, p]) => ({ text, a: p, b: mapB.get(text), absDiff: Math.abs(p - mapB.get(text)) }))
  const setA = new Set(a.map(([t]) => t))
  return {
    orderA: a.map(([t]) => t),
    orderB: b.map(([t]) => t),
    sameOrder: a.length === b.length && a.every(([t], i) => t === b[i][0]),
    onlyInA: a.map(([t]) => t).filter((t) => !mapB.has(t)),
    onlyInB: b.map(([t]) => t).filter((t) => !setA.has(t)),
    shared,
    maxSharedAbsDiff: shared.length ? Math.max(...shared.map((s) => s.absDiff)) : null,
  }
}
const changed = (c) => !c.sameOrder || c.onlyInA.length > 0 || c.onlyInB.length > 0 || (c.maxSharedAbsDiff ?? 0) > changeTolerance

// ---- H1: the same ending after different preceding text ----
const h1 = []
for (const [pair, members] of Map.groupBy(fixture.prompts.filter((p) => p.pair), (p) => p.pair)) {
  const [a, b] = members.map((m) => m.id)
  const passes = [1, 2].map((pass) => {
    const ra = find(a, `pass-${pass}`), rb = find(b, `pass-${pass}`)
    const sa = ra?.status === 200 ? ra.body.steps[0] : null, sb = rb?.status === 200 ? rb.body.steps[0] : null
    if (!usable(sa) || !usable(sb)) return { pass, usable: false }
    const comparison = compare(sa, sb)
    return { pass, usable: true, changed: changed(comparison), ...comparison }
  })
  // Repeat variation: the same prompt in pass 1 and pass 2.
  const repeat = [a, b].map((id) => {
    const s1 = find(id, 'pass-1')?.body?.steps?.[0], s2 = find(id, 'pass-2')?.body?.steps?.[0]
    if (!usable(s1) || !usable(s2)) return { prompt: id, usable: false }
    const c = compare(s1, s2)
    return { prompt: id, usable: true, changed: changed(c), sameOrder: c.sameOrder, sameSet: c.onlyInA.length === 0 && c.onlyInB.length === 0, maxSharedAbsDiff: c.maxSharedAbsDiff }
  })
  const repeatVariation = Math.max(0, ...repeat.filter((r) => r.usable).map((r) => r.maxSharedAbsDiff ?? 0))
  const allUsable = passes.every((p) => p.usable) && repeat.every((r) => r.usable)
  // The protocol: classify as inconclusive when the change between the pair cannot be told apart from the variation
  // between repeats. A pair change is distinguishable when it changes the candidate order or set while every repeat
  // keeps both, or when its largest shared-candidate difference exceeds the largest repeat difference.
  const repeatsKeepOrderAndSet = repeat.every((r) => r.usable && r.sameOrder && r.sameSet)
  const distinguishable = (p) =>
    p.usable && p.changed && ((repeatsKeepOrderAndSet && (!p.sameOrder || p.onlyInA.length > 0 || p.onlyInB.length > 0)) || (p.maxSharedAbsDiff ?? 0) > repeatVariation)
  // The first version of this script (before the data were read) required repeats with no change above 0.001; it
  // classified both pairs as "inconclusive (repeats also vary)". It is kept for the record.
  const strictRule = passes.every((p) => p.usable && p.changed) && repeat.every((r) => r.usable && !r.changed)
  h1.push({
    pair, prompts: [a, b], passes, repeat, repeatVariation,
    classification: !allUsable ? 'inconclusive (unusable step)' : passes.every(distinguishable) ? 'differs' : passes.some((p) => p.changed) ? 'inconclusive (not distinguishable from repeat variation)' : 'no change beyond tolerance',
    firstScriptClassification: strictRule ? 'differs' : 'inconclusive (repeats also vary)',
  })
}

// ---- H2: greedy selection takes the most likely reported candidate ----
const h2 = { usableSteps: 0, consistent: 0, mismatches: [], skipped: [] }
for (const r of ok.filter((x) => x.request.selection === 'greedy')) {
  r.body.steps.forEach((step, index) => {
    if (!usable(step)) { h2.skipped.push({ id: r.id, step: index, warnings: step.warnings }); return }
    h2.usableSteps++
    const top = Math.max(...step.candidates.map((c) => c.probability))
    if (step.selectedRank !== null && step.probability >= top - greedyTie) h2.consistent++
    else h2.mismatches.push({ id: r.id, step: index, chosen: step.text, chosenProbability: step.probability, top, selectedRank: step.selectedRank })
  })
}

// ---- H3: sampling variability ----
const h3 = fixture.plan.h2h4.prompts.map((prompt) => {
  const seeds = ['sampling-seed-42', 'sampling-seed-1', 'sampling-seed-2'].map((label) => find(prompt, label))
  const repeat = find(prompt, 'sampling-seed-42-repeat')
  const texts = seeds.filter((r) => r?.status === 200).map((r) => r.body.generatedText)
  const lowerRank = []
  for (const r of [...seeds, repeat].filter((x) => x?.status === 200))
    r.body.steps.forEach((step, index) => {
      if (!usable(step)) return
      const top = Math.max(...step.candidates.map((c) => c.probability))
      if (step.selectedRank === null || step.probability < top - greedyTie)
        lowerRank.push({ id: r.id, step: index, chosen: step.text, rank: step.selectedRank === null ? 'outside the 5' : step.selectedRank + 1 })
    })
  const s42 = seeds[0]
  return {
    prompt,
    continuations: seeds.map((r) => ({ id: r.id, status: r.status, text: r.body?.generatedText ?? null })),
    distinctContinuations: new Set(texts).size,
    usableRuns: texts.length,
    lowerRankSelections: lowerRank,
    seed42Repeat: s42?.status === 200 && repeat?.status === 200
      ? { sameText: s42.body.generatedText === repeat.body.generatedText, sameSteps: JSON.stringify(s42.body.steps.map((s) => s.text)) === JSON.stringify(repeat.body.steps.map((s) => s.text)) }
      : 'unusable',
  }
})

// ---- H4: after different first selections, the next candidates differ ----
const h4 = []
for (const prompt of fixture.plan.h2h4.prompts) {
  const runs = ['sampling-seed-42', 'sampling-seed-1', 'sampling-seed-2'].map((label) => find(prompt, label))
  for (const [i, j] of [[0, 1], [0, 2], [1, 2]]) {
    const x = runs[i], y = runs[j]
    const entry = { prompt, pair: [x.label, y.label] }
    if (x.status !== 200 || y.status !== 200) { h4.push({ ...entry, eligible: false, reason: 'failed run' }); continue }
    const [x0, x1] = x.body.steps, [y0, y1] = y.body.steps
    if (!usable(x0) || !usable(y0)) { h4.push({ ...entry, eligible: false, reason: 'unusable first step' }); continue }
    if (x0.text === y0.text) { h4.push({ ...entry, eligible: false, reason: 'same first selection' }); continue }
    if (!usable(x1) || !usable(y1)) { h4.push({ ...entry, eligible: false, reason: 'unusable second step' }); continue }
    const c = compare(x1, y1)
    h4.push({ ...entry, eligible: true, firstSelections: [x0.text, y0.text], changed: changed(c), ...c })
  }
}
// Reference for H4: the second step of the seed-42 run and its repeat, when both chose the same first token.
const h4Repeat = fixture.plan.h2h4.prompts.map((prompt) => {
  const a = find(prompt, 'sampling-seed-42'), b = find(prompt, 'sampling-seed-42-repeat')
  if (a?.status !== 200 || b?.status !== 200) return { prompt, usable: false }
  const [a0, a1] = a.body.steps, [b0, b1] = b.body.steps
  if (!usable(a0) || !usable(b0) || a0.text !== b0.text || !usable(a1) || !usable(b1)) return { prompt, usable: false }
  const c = compare(a1, b1)
  return { prompt, usable: true, changed: changed(c), sameOrder: c.sameOrder, maxSharedAbsDiff: c.maxSharedAbsDiff }
})

// ---- Secondary descriptive values ----
const runs = results.map((r) => ({
  id: r.id,
  status: r.status,
  errorCodes: r.status === 200 ? [] : (r.body?.errors ?? []).map((e) => e.code).concat(r.clientError ? [r.clientError] : []),
  generatedText: r.body?.generatedText ?? null,
  steps: r.body?.steps?.length ?? null,
  generatedTokenCount: r.body?.generatedTokenCount ?? null,
  stopReason: r.body?.stopReason ?? null,
  totalDurationSeconds: r.body?.totalDurationSeconds ?? null,
  wallMs: r.wallMs,
}))

const summary = {
  computedAt: new Date().toISOString(),
  model: raw.model,
  host: raw.host,
  requests: { planned: raw.manifest.requests.count, recorded: results.length, http200: ok.length },
  validation,
  h1: {
    pairs: h1,
    supported: h1.some((p) => p.classification === 'differs'),
    rule: 'Supported if at least one pair differs (order, set or a shared probability beyond 0.001) in both passes, by more than the variation between repeats of the same prompt. Correction of 2026-12-22, made after reading the data to match the protocol wording; the first rule (repeats with no change above 0.001) is kept as firstScriptClassification.',
  },
  h2: { ...h2, supported: h2.usableSteps > 0 && h2.mismatches.length === 0 },
  h3: {
    prompts: h3,
    supported: h3.some((p) => p.distinctContinuations > 1 && p.lowerRankSelections.length > 0),
    rule: 'Supported if, for at least one prompt, the three seeds give more than one continuation and at least one selection is not the most likely reported candidate.',
  },
  h4: {
    pairs: h4,
    eligiblePairs: h4.filter((p) => p.eligible).length,
    changedPairs: h4.filter((p) => p.eligible && p.changed).length,
    repeatReference: h4Repeat,
    supported: h4.some((p) => p.eligible && p.changed),
  },
  runs,
}
writeFileSync(join(here, 'summary.json'), JSON.stringify(summary, null, 2) + '\n')
process.stdout.write(
  `requests ${ok.length}/${results.length} ok; validation: ${validation.probabilityMismatches} probability and ${validation.remainderMismatches} remainder mismatches, ${validation.stepsWithWarnings} steps with warnings\n` +
    `H1 ${summary.h1.supported ? 'supported' : 'not supported/inconclusive'}: ${h1.map((p) => `${p.pair} ${p.classification}`).join('; ')}\n` +
    `H2 ${summary.h2.supported ? 'supported' : 'not supported'}: ${h2.consistent}/${h2.usableSteps} usable greedy steps consistent, ${h2.skipped.length} skipped\n` +
    `H3 ${summary.h3.supported ? 'supported' : 'not supported'}: ${h3.map((p) => `${p.prompt} ${p.distinctContinuations} distinct, ${p.lowerRankSelections.length} lower-rank`).join('; ')}\n` +
    `H4 ${summary.h4.supported ? 'supported' : 'not supported/inconclusive'}: ${summary.h4.changedPairs}/${summary.h4.eligiblePairs} eligible pairs changed\n`,
)
