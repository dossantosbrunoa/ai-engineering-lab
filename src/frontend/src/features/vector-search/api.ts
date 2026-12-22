import { isObject, postLabRequest } from '@/lib/labApi'
import {
  apiErrorCodes,
  limits,
  type ApiError,
  type MethodResult,
  type RecordSource,
  type Result,
  type SearchRequest,
  type SearchResponse,
  type SearchResultItem,
  type SeedProgress,
  type StatusResponse,
} from './types'

export const apiPrefix = '/api/labs/vector-search/'

// Every endpoint is a POST with a JSON body, so the shared helper is used as is.
function post<Response>(path: string, body: unknown, isResponse: (value: unknown) => value is Response, signal?: AbortSignal) {
  return postLabRequest({ endpoint: apiPrefix + path, body, errorCodes: apiErrorCodes, isResponse, signal }) as Promise<
    Result<Response>
  >
}

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)
const isString = (value: unknown): value is string => typeof value === 'string'
const isNullableNumber = (value: unknown) => value === null || isNumber(value)

function isSource(value: unknown): value is RecordSource | null {
  if (value === null) return true
  if (!isObject(value)) return false
  return ['sourceId', 'articleId', 'title', 'sourceUrl', 'language', 'datasetSource', 'datasetSnapshot', 'datasetRevision'].every(
    (key) => isString(value[key]),
  )
}

export function isStatus(value: unknown): value is StatusResponse {
  if (!isObject(value) || !isObject(value.corpus) || !Array.isArray(value.indexes)) return false
  return (
    typeof value.databaseReachable === 'boolean' &&
    typeof value.databasePrepared === 'boolean' &&
    typeof value.corpus.available === 'boolean' &&
    isNumber(value.corpus.count) &&
    isNumber(value.seedRecords) &&
    isNumber(value.seedRecordsInTarget) &&
    typeof value.storedCorpusMismatch === 'boolean' &&
    isSeedProgress(value.seed) &&
    isString(value.model) &&
    value.indexes.every(
      (index: unknown) =>
        isObject(index) &&
        (index.method === 'hnsw' || index.method === 'ivfflat') &&
        typeof index.ready === 'boolean' &&
        isNullableNumber(index.sizeBytes) &&
        isNullableNumber(index.buildMilliseconds),
    )
  )
}

const isKnownError = (value: unknown) =>
  isObject(value) && typeof value.code === 'string' && (apiErrorCodes as readonly string[]).includes(value.code)

export const isSeedProgress = (value: unknown): value is SeedProgress =>
  isObject(value) &&
  typeof value.running === 'boolean' &&
  (value.targetSize === null || isNumber(value.targetSize)) &&
  isNumber(value.committed) &&
  (value.phase === null || value.phase === 'embedding' || value.phase === 'indexing') &&
  (value.indexBuilding === null || value.indexBuilding === 'hnsw' || value.indexBuilding === 'ivfflat') &&
  typeof value.cancelRequested === 'boolean' &&
  (value.error === null || isKnownError(value.error))

const isResult = (value: unknown): value is SearchResultItem =>
  isObject(value) && isNumber(value.rank) && isNumber(value.id) && isString(value.kind) && isString(value.textStart) && isSource(value.source) && isNumber(value.distance)

const isMethodResult = (value: unknown): value is MethodResult =>
  isObject(value) &&
  (value.method === 'exact' || value.method === 'hnsw' || value.method === 'ivfflat') &&
  isString(value.methodUsed) &&
  typeof value.planMatches === 'boolean' &&
  Array.isArray(value.results) &&
  value.results.every(isResult) &&
  isNumber(value.medianMilliseconds) &&
  (value.recall === null || (isNumber(value.recall) && value.recall >= 0 && value.recall <= 1)) &&
  Array.isArray(value.missedExactIds) &&
  typeof value.boundaryTie === 'boolean'

export const isSearch = (value: unknown): value is SearchResponse =>
  isObject(value) &&
  isNumber(value.k) &&
  isNumber(value.records) &&
  isString(value.queryProfile) &&
  Array.isArray(value.exactNeighbors) &&
  value.exactNeighbors.every(isResult) &&
  Array.isArray(value.methods) &&
  value.methods.every(isMethodResult)

export const getStatus = (signal?: AbortSignal) => post('status', {}, isStatus, signal)
export const prepareDatabase = () => post('setup', {}, isStatus)
// The loading runs in the background on the server, which also builds the HNSW and IVFFlat indexes at its end. The
// page starts it, then follows it with its progress until it stops.
/** How often the page reads the progress of a running loading. Tests shorten it. */
export const seedPolling = { intervalMs: 2000 }
// There is nothing to choose: the loading always stores every passage of the corpus.
export const startSeed = () => post('seed/start', {}, isSeedProgress)
export const getSeedProgress = () => post('seed/progress', {}, isSeedProgress)
export const cancelSeed = () => post('seed/cancel', {}, isSeedProgress)
export const search = (request: SearchRequest) => post('search', request, isSearch)

// Half of a UTF-16 pair without its other half. JSON.stringify sends it as an escape that the API's JSON reader
// rejects without saying which field has it, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/

// Blank by .NET's definition (Char.IsWhiteSpace), which the API's String.IsNullOrWhiteSpace uses.
const blank = /^[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]*$/

/** The errors the API would return for this search text, with the same codes and parameters. */
export function findTextErrors(text: string): ApiError[] {
  if (blank.test(text)) return [{ code: 'TEXT_REQUIRED', field: 'text' }]
  if (text.length > limits.maxTextLength) {
    return [{ code: 'TEXT_TOO_LONG', field: 'text', parameters: { maxLength: limits.maxTextLength, actual: text.length } }]
  }
  return loneSurrogate.test(text) ? [{ code: 'INVALID_TEXT', field: 'text' }] : []
}
