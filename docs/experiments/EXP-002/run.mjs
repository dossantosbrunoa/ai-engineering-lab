// EXP-002: sends the protocol's four inputs to the running LAB-002 API, saves each exact request and raw
// response next to this script and prints a summary.
//
// Usage (from the repository root, with the API running on http://127.0.0.1:5080):
//   node docs/experiments/EXP-002/run.mjs
//
// Investigation A (H1): two ASCII inputs of the same length, "house" and "xqzpt".
// Investigation B (H2): the LAB-002 sample files datasets/tokenization/portuguese.txt and english.txt.
//
// The shared-subword analysis below is computed by this script from the raw responses; it is not a metric of
// the lab. Each token's position in the text is found by adding up the lengths of the preceding token values
// (valid because every token of these inputs has a value; the script stops if one does not). A word is a
// maximal run of letters or digits. For every ID that occurs more than once, the script lists the word each
// occurrence belongs to and whether the token covers the whole word or only part of it. An ID counts as shared
// subword evidence only if its occurrences belong to at least two different words and at least one occurrence
// is a proper part of its word; whitespace-only and punctuation-only tokens are excluded.
import { createHash } from 'node:crypto'
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const api = process.env.API_URL ?? 'http://127.0.0.1:5080'
const dataset = (name) => readFileSync(join(here, '../../../datasets/tokenization', name), 'utf8')

const cases = [
  { id: 'a1', text: 'house' },
  { id: 'a2', text: 'xqzpt' },
  { id: 'b1', file: 'portuguese.txt', text: dataset('portuguese.txt') },
  { id: 'b2', file: 'english.txt', text: dataset('english.txt') },
]

const isWordChar = (ch) => /[\p{L}\p{N}]/u.test(ch)

function words(text) {
  return [...text.matchAll(/[\p{L}\p{N}]+/gu)].map((match) => ({ start: match.index, end: match.index + match[0].length, word: match[0] }))
}

function sharedSubwords(text, tokens) {
  const spans = []
  let position = 0
  for (const token of tokens) {
    if (token.value === null) throw new Error(`token ${token.index} has no value; the position analysis needs every value`)
    spans.push({ ...token, start: position, end: position + token.value.length })
    position += token.value.length
  }
  if (position !== text.length || spans.map((span) => span.value).join('') !== text) throw new Error('token values do not rebuild the text')

  const wordList = words(text)
  const occurrences = new Map()
  for (const span of spans) {
    if (![...span.value].some(isWordChar)) continue // whitespace or punctuation only
    // The letters of the token (a leading space belongs to the token, not to the word).
    let start = span.start
    while (start < span.end && !isWordChar(text[start])) start++
    const word = wordList.find((candidate) => candidate.start <= start && start < candidate.end)
    const part = { index: span.index, value: span.value, word: word.word, wordStart: word.start, wholeWord: start === word.start && span.end >= word.end }
    occurrences.set(span.id, [...(occurrences.get(span.id) ?? []), part])
  }

  return [...occurrences.entries()]
    .filter(([, parts]) => parts.length > 1)
    .map(([id, parts]) => ({
      id,
      occurrences: parts.length,
      distinctWords: new Set(parts.map((part) => `${part.word}@${part.wordStart}`)).size,
      properPart: parts.some((part) => !part.wholeWord),
      parts: parts.map(({ index, value, word, wholeWord }) => ({ index, value, word, wholeWord })),
    }))
    .map((entry) => ({ ...entry, sharedSubwordEvidence: entry.distinctWords > 1 && entry.properPart }))
}

const summaries = {}
for (const { id, file, text } of cases) {
  const request = { text }
  const body = JSON.stringify(request)
  const response = await fetch(`${api}/api/labs/tokenization/run`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body })
  const raw = await response.text()
  if (!response.ok) throw new Error(`${id}: HTTP ${response.status} ${raw}`)
  writeFileSync(join(here, `request-${id}.json`), JSON.stringify(request, null, 2) + '\n')
  writeFileSync(join(here, `response-${id}.json`), JSON.stringify(JSON.parse(raw), null, 2) + '\n')
  const result = JSON.parse(raw)

  const summary = {
    case: id,
    ...(file ? { file, sha256: createHash('sha256').update(text, 'utf8').digest('hex') } : { input: text }),
    httpStatus: response.status,
    tokenizer: result.tokenizer,
    encoding: result.encoding,
    textLength: result.metrics.textLength,
    inputLength: text.length,
    tokenCount: result.metrics.tokenCount,
    ids: result.tokens.map((token) => token.id),
    values: result.tokens.map((token) => token.value),
  }
  if (file) summary.repeatedIds = sharedSubwords(text, result.tokens)
  summaries[id] = summary
  console.log(JSON.stringify(summary))
}

console.log(
  JSON.stringify({
    investigation: 'A',
    sameLength: summaries.a1.textLength === summaries.a2.textLength,
    tokenCountDifference: summaries.a2.tokenCount - summaries.a1.tokenCount,
  }),
)
