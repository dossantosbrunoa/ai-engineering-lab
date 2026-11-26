// EXP-001: sends the bundled sample to the running LAB-001 API with fixed size 80 and overlap 0, 10
// and 20, saves each raw response next to this script and prints a summary.
//
// Usage (from the repository root, with the API running on http://127.0.0.1:5080):
//   node docs/experiments/EXP-001/run.mjs
//
// The boundary analysis below is computed by this script from the raw responses; it is not a metric
// of the lab. For every chunk that ends inside a word, it finds that word in the original text and
// checks whether the next chunk contains the whole word. It also counts the chunks that *start*
// inside a word (the lab's "Cuts inside words" only looks at chunk ends), using the same rule as the
// backend: the characters on both sides of the position are letters or digits.
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const text = readFileSync(join(here, '../../../datasets/chunking/sample.txt'), 'utf8')
const api = process.env.API_URL ?? 'http://127.0.0.1:5080'
const overlaps = [0, 10, 20]
const chunkSize = 80

const isWordChar = (ch) => ch !== undefined && /[\p{L}\p{N}]/u.test(ch)

function wordAround(position) {
  let start = position
  let end = position
  while (start > 0 && isWordChar(text[start - 1])) start--
  while (end < text.length && isWordChar(text[end])) end++
  return { start, end, word: text.slice(start, end) }
}

for (const overlap of overlaps) {
  const request = { text, strategy: 'fixed', chunkSize, overlap }
  const response = await fetch(`${api}/api/labs/chunking/run`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  if (!response.ok) throw new Error(`overlap ${overlap}: HTTP ${response.status} ${await response.text()}`)
  const body = await response.json()
  writeFileSync(join(here, `response-size${chunkSize}-overlap${overlap}.json`), JSON.stringify(body, null, 2) + '\n')

  const m = body.metrics
  const volumeIncrease = (m.totalChunkLength - m.textLength) / m.textLength
  const boundaries = body.chunks
    .filter((chunk) => chunk.endsMidWord)
    .map((chunk) => {
      const next = body.chunks[chunk.index + 1]
      const { start, end, word } = wordAround(chunk.end)
      const wholeInNext = next !== undefined && next.start <= start && next.end >= end
      return { chunk: chunk.index, cutAt: chunk.end, word, wholeInNextChunk: wholeInNext }
    })
  const startsMidWord = body.chunks
    .filter((chunk) => chunk.start > 0 && isWordChar(text[chunk.start - 1]) && isWordChar(text[chunk.start]))
    .map((chunk) => ({ chunk: chunk.index, startsAt: chunk.start, beginning: chunk.content.slice(0, 12) }))

  console.log(
    JSON.stringify({
      chunkSize,
      overlap,
      chunkCount: m.chunkCount,
      textLength: m.textLength,
      totalChunkLength: m.totalChunkLength,
      repeatedLength: m.repeatedLength,
      volumeIncrease: Number(volumeIncrease.toFixed(4)),
      midWordCuts: m.midWordCuts,
      boundaries,
      startsMidWord,
    }),
  )
}
