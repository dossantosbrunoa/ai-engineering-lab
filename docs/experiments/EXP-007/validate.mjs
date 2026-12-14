// EXP-007 step 1: resolves every target position of fixture.json with the LAB-007 /tokenize endpoint (no layer is run),
// checks each case's design and, with --freeze, writes manifest.json with the SHA-256 of fixture.json and of the
// resolved cases. run.mjs refuses to run without a matching manifest.
// Usage (from the repository root, with the lab running): node docs/experiments/EXP-007/validate.mjs [--freeze] [base URL]
import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const args = process.argv.slice(2)
const freeze = args.includes('--freeze')
const base = (args.find((a) => !a.startsWith('--')) ?? 'http://127.0.0.1:8080').replace(/\/$/, '') + '/api/labs/token-embeddings/'
const fixtureBytes = readFileSync(join(here, 'fixture.json'))
const fixture = JSON.parse(fixtureBytes.toString('utf8'))
// Line endings are normalized first, so a Git checkout with CRLF conversion keeps the same hash.
const sha256 = (bytes) => createHash('sha256').update(Buffer.from(bytes.toString('utf8').replace(/\r\n/g, '\n'))).digest('hex')

async function post(path, body) {
  const response = await fetch(base + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })
  return { status: response.status, json: await response.json() }
}

const sameIds = (x, y) => x.length === y.length && x.every((t, i) => t.id === y[i].id)

const resolved = []
for (const c of fixture.cases) {
  const { status, json } = await post('tokenize', { textA: c.a.text, textB: c.b.text })
  const problems = []
  let a = null
  let b = null
  if (status !== 200) {
    problems.push(`tokenize: HTTP ${status} ${JSON.stringify(json.errors ?? json)}`)
  } else {
    const find = (tokens, side) => {
      const matches = tokens.filter((t) => t.value === side.target)
      const token = matches[side.occurrence - 1]
      if (!token) problems.push(`target ${JSON.stringify(side.target)} occurrence ${side.occurrence} not found`)
      return token ?? null
    }
    a = find(json.a.tokens, c.a)
    b = find(json.b.tokens, c.b)
    if (a && b) {
      const ta = json.a.tokens
      const tb = json.b.tokens
      const prefixA = ta.slice(0, a.position)
      const prefixB = tb.slice(0, b.position)
      switch (c.group) {
        case 'changed-prefix':
          if (a.id !== b.id) problems.push('target IDs differ')
          if (a.position !== b.position) problems.push(`positions differ (${a.position}, ${b.position})`)
          if (sameIds(prefixA, prefixB)) problems.push('the tokens before the target are identical')
          break
        case 'changed-suffix':
          if (a.id !== b.id || a.position !== b.position) problems.push('target ID or position differs')
          if (!sameIds(prefixA, prefixB)) problems.push('the tokens before the target differ')
          if (sameIds(ta, tb)) problems.push('the sentences are identical')
          break
        case 'identical':
          if (!sameIds(ta, tb) || a.position !== b.position) problems.push('not identical')
          break
        case 'different-token':
          if (a.id === b.id) problems.push('target IDs are equal')
          break
        case 'position-mismatch':
        case 'repeated-token':
          if (a.id !== b.id) problems.push('target IDs differ')
          if (a.position === b.position) problems.push('positions are equal')
          break
        default:
          problems.push(`unknown group ${c.group}`)
      }
      if (c.kind === 'layers' && (a.position === 0 || b.position === 0)) problems.push('position 0 cannot run layers')
    }
  }
  resolved.push({
    id: c.id,
    group: c.group,
    kind: c.kind,
    valid: problems.length === 0,
    problems,
    model: json.model ?? null,
    a: { text: c.a.text, tokenCount: json.a?.tokens.length ?? null, tokens: json.a?.tokens ?? null, target: a },
    b: { text: c.b.text, tokenCount: json.b?.tokens.length ?? null, tokens: json.b?.tokens ?? null, target: b },
  })
  process.stdout.write(`${c.id.padEnd(7)} ${problems.length === 0 ? 'valid  ' : 'INVALID'} A=${a ? `${a.id}@${a.position}` : '-'} B=${b ? `${b.id}@${b.position}` : '-'} ${problems.join('; ')}\n`)
}

const resolvedBytes = Buffer.from(JSON.stringify({ fixtureSha256: sha256(fixtureBytes), cases: resolved }, null, 2) + '\n')
writeFileSync(join(here, 'resolved.json'), resolvedBytes)
const invalid = resolved.filter((r) => !r.valid).length
process.stdout.write(`${resolved.length} cases, ${invalid} invalid. Wrote resolved.json.\n`)

if (freeze) {
  if (existsSync(join(here, 'manifest.json'))) throw new Error('manifest.json already exists: the fixture is frozen. A new fixture is a new, labelled run.')
  const manifest = {
    frozenAt: new Date().toISOString(),
    fixture: { file: 'fixture.json', sha256: sha256(fixtureBytes) },
    resolved: { file: 'resolved.json', sha256: sha256(resolvedBytes) },
    invalidCases: resolved.filter((r) => !r.valid).map((r) => ({ id: r.id, problems: r.problems })),
  }
  writeFileSync(join(here, 'manifest.json'), JSON.stringify(manifest, null, 2) + '\n')
  process.stdout.write('Frozen: wrote manifest.json.\n')
}
