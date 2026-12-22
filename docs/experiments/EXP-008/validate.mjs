// EXP-008 step 1: checks the design of fixture.json and builds the ordered request plan (requests.json); with --freeze
// it also writes manifest.json with the SHA-256 of both files. It does not call the model. run.mjs refuses to run
// without a matching manifest, so the prompts and the plan cannot change after the freeze.
// Usage (from the repository root): node docs/experiments/EXP-008/validate.mjs [--freeze]
import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const freeze = process.argv.includes('--freeze')
// Line endings are normalized first, so a Git checkout with CRLF conversion keeps the same hash.
const sha256 = (text) => createHash('sha256').update(Buffer.from(text.replace(/\r\n/g, '\n'))).digest('hex')

const fixtureText = readFileSync(join(here, 'fixture.json'), 'utf8')
const fixture = JSON.parse(fixtureText)
const problems = []
const byId = new Map(fixture.prompts.map((p) => [p.id, p]))

// The LAB-008 rules: required, at most 300 UTF-16 code units; the protocol adds "no leading or trailing spaces".
for (const p of fixture.prompts) {
  if (p.text.trim() !== p.text) problems.push(`${p.id}: leading or trailing whitespace`)
  if (p.text.length === 0 || p.text.length > 300) problems.push(`${p.id}: length ${p.text.length} outside 1-300`)
}
if (byId.size !== fixture.prompts.length) problems.push('duplicate prompt IDs')

// H1 pairs end with the same incomplete phrase and differ before it.
const pairs = Map.groupBy(fixture.prompts.filter((p) => p.pair), (p) => p.pair)
for (const [pair, members] of pairs) {
  if (members.length !== 2) { problems.push(`${pair}: ${members.length} members`); continue }
  const [a, b] = members.map((m) => m.text.split(' '))
  const lastTwo = (words) => words.slice(-2).join(' ')
  if (lastTwo(a) !== lastTwo(b)) problems.push(`${pair}: the endings differ ("${lastTwo(a)}", "${lastTwo(b)}")`)
  if (a.join(' ') === b.join(' ')) problems.push(`${pair}: identical texts`)
}

const request = (prompt, settings) => ({
  text: byId.get(prompt).text,
  selection: settings.selection,
  temperature: settings.temperature,
  seed: settings.seed,
  maxNewTokens: settings.maxNewTokens,
})

// The fixed order: H1 pass 1 for the four prompts, then pass 2; then, prompt by prompt, the six H2-H4 runs.
const requests = []
const { h1, h2h4 } = fixture.plan
for (let pass = 1; pass <= h1.passes; pass++)
  for (const prompt of h1.prompts) {
    if (!byId.has(prompt)) problems.push(`unknown prompt ${prompt}`)
    else requests.push({ id: `h1-${prompt}-pass-${pass}`, group: 'h1', prompt, label: `pass-${pass}`, request: request(prompt, h1.request) })
  }
for (const prompt of h2h4.prompts)
  for (const run of h2h4.runs) {
    if (!byId.has(prompt)) problems.push(`unknown prompt ${prompt}`)
    else requests.push({ id: `h2h4-${prompt}-${run.label}`, group: 'h2h4', prompt, label: run.label, request: request(prompt, { ...run, maxNewTokens: h2h4.maxNewTokens }) })
  }
if (requests.length !== 32) problems.push(`${requests.length} planned requests instead of 32`)

if (problems.length > 0) {
  process.stdout.write(`Invalid fixture:\n- ${problems.join('\n- ')}\n`)
  process.exit(1)
}
const requestsText = JSON.stringify({ fixtureSha256: sha256(fixtureText), requests }, null, 2) + '\n'
process.stdout.write(`Fixture valid: ${fixture.prompts.length} prompts, ${requests.length} planned requests plus 1 warm-up.\n`)

if (freeze) {
  if (existsSync(join(here, 'manifest.json'))) throw new Error('manifest.json already exists: the fixture is already frozen.')
  writeFileSync(join(here, 'requests.json'), requestsText)
  writeFileSync(
    join(here, 'manifest.json'),
    JSON.stringify(
      {
        frozenAt: new Date().toISOString(),
        fixture: { file: 'fixture.json', sha256: sha256(fixtureText) },
        requests: { file: 'requests.json', sha256: sha256(requestsText), count: requests.length },
      },
      null,
      2,
    ) + '\n',
  )
  process.stdout.write('Frozen: requests.json and manifest.json written.\n')
}
