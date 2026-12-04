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
  type SeedResponse,
  type StatusResponse,
} from './types'

export const apiPrefix = '/api/labs/vector-database/'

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
    isNumber(value.seedRecordsInTarget) &&
    isString(value.model) &&
    Array.isArray(value.targetSizes) &&
    value.targetSizes.every(isNumber) &&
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

export const isSeed = (value: unknown): value is SeedResponse =>
  isObject(value) && isNumber(value.committed) && isNumber(value.remaining) && isNumber(value.targetSize)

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
// The batch that completes the collection also builds the HNSW and IVFFlat indexes on the server.
export const seedBatch = (targetSize: number, signal?: AbortSignal) => post('seed', { targetSize }, isSeed, signal)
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
