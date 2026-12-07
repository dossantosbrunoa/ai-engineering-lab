// EXP-005, hypotheses H1 and H2, against the lab database of the Compose `postgres` service and the Compose `ollama`
// service (neither publishes a port the script needs: it runs psql and a raw HTTP request inside the containers).
//
// H1: (a) 5 stored passages are embedded again by Ollama, the way the API does it (document prefix, truncate =
// false, one input per call instead of the API's batches), and compared with the stored vectors; (b) the two vector
// columns are equal; (c) with --restart, a checksum of every stored vector is taken, the postgres container is
// restarted with its volume, and the checksum is taken again.
// H2: each query text is embedded with the query prefix; the cosine distance to every stored vector is computed
// here, in double precision, independently of PostgreSQL; the 10 nearest (distance, then ID) are compared with the
// exact search the API returned in a run (result-<query>-exact.json).
//
// Usage (from the repository root): node docs/experiments/EXP-005/verify.mjs <run folder> <output file> [--restart]
// The passages are read from the local corpus (datasets/vector-database/corpus.jsonl); no text is written to the
// output, only IDs, hashes, distances and differences.
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const root = resolve(here, '../../..')
const model = 'embeddinggemma:300m-qat-q4_0'
const documentPrefix = 'title: none | text: '
const queryPrefix = 'task: search result | query: '
const k = 10

const [runArgument, outputArgument, flag] = process.argv.slice(2)
if (!runArgument || !outputArgument) {
  console.error('Usage: node docs/experiments/EXP-005/verify.mjs <run folder> <output file> [--restart]')
  process.exit(2)
}
const runFolder = resolve(runArgument)
const outputFile = resolve(outputArgument)
if (existsSync(outputFile)) {
  console.error(`The output file already exists: ${outputFile}. Nothing was done.`)
  process.exit(2)
}

const run = (file, args, input) =>
  execFileSync(file, args, { cwd: root, input, encoding: 'utf8', maxBuffer: 1024 * 1024 * 1024, stdio: ['pipe', 'pipe', 'pipe'] })
// DATABASE selects the database of the postgres service (default: the lab's own, ai_lab).
const database = process.env.DATABASE ?? 'ai_lab'
const sql = (query) => run('docker', ['compose', 'exec', '-T', 'postgres', 'psql', '-U', 'ai_lab', '-d', database, '-At', '-c', query]).trim()
const sha256 = (text) => createHash('sha256').update(text).digest('hex')

/** POST /api/embed inside the ollama container, with the exact body the API sends (model, input, truncate). */
function embed(inputs) {
  const body = JSON.stringify({ model, input: inputs, truncate: false })
  // LC_ALL=C makes ${#body} count bytes, as Content-Length requires.
  const script =
    'export LC_ALL=C; body=$(cat); exec 3<>/dev/tcp/127.0.0.1/11434; ' +
    'printf "POST /api/embed HTTP/1.0\\r\\nHost: localhost\\r\\nContent-Type: application/json\\r\\nContent-Length: %d\\r\\n\\r\\n%s" "${#body}" "$body" >&3; cat <&3'
  const raw = run('docker', ['compose', 'exec', '-T', 'ollama', 'bash', '-c', script], body)
  const status = raw.split('\r\n')[0]
  if (!status.includes(' 200 ')) throw Error(`Ollama: ${status}`)
  const parsed = JSON.parse(raw.slice(raw.indexOf('\r\n\r\n') + 4))
  if (parsed.model !== model || parsed.embeddings.length !== inputs.length) throw Error('Unexpected Ollama answer')
  return parsed.embeddings
}

const cosineDistance = (a, b) => {
  let dot = 0, na = 0, nb = 0
  for (let i = 0; i < a.length; i++) {
    dot += a[i] * b[i]
    na += a[i] * a[i]
    nb += b[i] * b[i]
  }
  return 1 - dot / (Math.sqrt(na) * Math.sqrt(nb))
}

const checksum = () => {
  const [hash, count, equal] = sql(
    "SELECT md5(string_agg(embedding_hnsw::text, ';' ORDER BY id)), count(*), bool_and(embedding_hnsw = embedding_ivfflat) FROM vector_records",
  ).split('|')
  return { md5OfAllVectors: hash, records: Number(count), columnsEqual: equal === 't' }
}

const result = { experiment: 'EXP-005', checkedAt: new Date().toISOString(), database, runFolder: runArgument, k }

// ---- Stored vectors (read once, in ID order) ----
const stored = sql("COPY (SELECT id, source_id, embedding_hnsw::text FROM vector_records ORDER BY id) TO STDOUT")
  .split('\n')
  .map((line) => {
    const [id, sourceId, vector] = line.split('\t')
    return { id: Number(id), sourceId, vector: vector.slice(1, -1).split(',').map(Number) }
  })
result.storedRecords = stored.length
result.dimensions = [...new Set(stored.map((row) => row.vector.length))]

// ---- H1 (b) and (c) ----
result.h1Checksum = { before: checksum() }
if (flag === '--restart') {
  run('docker', ['compose', 'restart', 'postgres'])
  for (let attempt = 0; ; attempt++) {
    try {
      run('docker', ['compose', 'exec', '-T', 'postgres', 'pg_isready', '-U', 'ai_lab', '-d', database])
      sql('SELECT 1')
      break
    } catch (error) {
      if (attempt === 60) throw error
      execFileSync(process.execPath, ['-e', 'setTimeout(() => {}, 1000)'])
    }
  }
  result.h1Checksum.restartedAt = new Date().toISOString()
  result.h1Checksum.after = checksum()
}

// ---- H1 (a): 5 passages spread over the collection, embedded again one per call ----
const corpus = new Map(
  readFileSync(join(root, 'datasets/vector-database/corpus.jsonl'), 'utf8')
    .split('\n')
    .filter(Boolean)
    .map((line) => JSON.parse(line))
    .map((record) => [record.id, record]),
)
const positions = [0, Math.floor(stored.length / 4), Math.floor(stored.length / 2), Math.floor((3 * stored.length) / 4), stored.length - 1]
result.h1Fidelity = positions.map((position) => {
  const row = stored[position]
  const passage = corpus.get(row.sourceId)
  const [fresh] = embed([documentPrefix + passage.text])
  let maxAbsoluteDifference = 0
  for (let i = 0; i < fresh.length; i++) maxAbsoluteDifference = Math.max(maxAbsoluteDifference, Math.abs(fresh[i] - row.vector[i]))
  return {
    id: row.id,
    sourceId: row.sourceId,
    textSha256: passage.text_sha256,
    textSha256Matches: sha256(passage.text) === passage.text_sha256,
    maxAbsoluteDifference,
    cosineDistanceStoredToFresh: cosineDistance(fresh, row.vector),
  }
})

// ---- H2: independent exact search ----
const queries = JSON.parse(readFileSync(join(here, 'queries.json'), 'utf8'))
result.h2 = queries.map((query) => {
  const [vector] = embed([queryPrefix + query.text])
  const ranked = stored
    .map((row) => ({ id: row.id, distance: cosineDistance(vector, row.vector) }))
    .sort((a, b) => a.distance - b.distance || a.id - b.id)
  const api = JSON.parse(readFileSync(join(runFolder, `result-${query.id}-exact.json`), 'utf8')).exactNeighbors
  const independent = ranked.slice(0, k)
  return {
    query: query.id,
    sameIdsInOrder: independent.every((row, index) => row.id === api[index]?.id),
    sameIdSet: independent.every((row) => api.some((item) => item.id === row.id)),
    maxDistanceDifference: Math.max(...independent.map((row, index) => Math.abs(row.distance - (api[index]?.distance ?? Infinity)))),
    // A tie at the boundary would make the K-th neighbor depend on the tie rule.
    gapBetweenKthAndNext: ranked[k].distance - ranked[k - 1].distance,
    independentIds: independent.map((row) => row.id),
    apiIds: api.map((item) => item.id),
  }
})

writeFileSync(outputFile, JSON.stringify(result, null, 2) + '\n')
console.log(`Saved ${outputFile}`)
console.log(JSON.stringify({ checksum: result.h1Checksum, fidelity: result.h1Fidelity.map((row) => row.maxAbsoluteDifference), h2: result.h2.map((row) => `${row.query}:${row.sameIdsInOrder}`) }))
