import { isObject, postLabRequest } from '@/lib/labApi'
import {
  apiErrorCodes,
  categoryKeys,
  examplesUnavailableReasons,
  limits,
  type ApiError,
  type Result,
  type SearchRequest,
  type SearchResponse,
  type SeedProgress,
  type StatusResponse,
} from './types'

export const apiPrefix = '/api/labs/hybrid-search/'

// Every endpoint is a POST with a JSON body, so the shared helper is used as is.
function post<Response>(path: string, body: unknown, isResponse: (value: unknown) => value is Response, signal?: AbortSignal) {
  return postLabRequest({ endpoint: apiPrefix + path, body, errorCodes: apiErrorCodes, isResponse, signal }) as Promise<
    Result<Response>
  >
}

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)
const isString = (value: unknown): value is string => typeof value === 'string'
const isNullableRank = (value: unknown) => value === null || value === undefined || (isNumber(value) && value >= 1)
const isReason = (value: unknown) => value === null || (examplesUnavailableReasons as readonly unknown[]).includes(value)
const isKnownError = (value: unknown) =>
  isObject(value) && typeof value.code === 'string' && (apiErrorCodes as readonly string[]).includes(value.code)

export const isSeedProgress = (value: unknown): value is SeedProgress =>
  isObject(value) &&
  typeof value.running === 'boolean' &&
  (value.expected === null || isNumber(value.expected)) &&
  isNumber(value.committed) &&
  typeof value.cancelRequested === 'boolean' &&
  (value.error === null || isKnownError(value.error))

export function isStatus(value: unknown): value is StatusResponse {
  if (!isObject(value) || !isObject(value.corpus) || !isObject(value.collection) || !Array.isArray(value.examples)) return false
  return (
    typeof value.databaseReachable === 'boolean' &&
    typeof value.databasePrepared === 'boolean' &&
    typeof value.corpus.available === 'boolean' &&
    isNumber(value.corpus.count) &&
    isNumber(value.collection.storedCount) &&
    typeof value.storedCorpusMismatch === 'boolean' &&
    (value.collection.expectedCount === null || isNumber(value.collection.expectedCount)) &&
    isString(value.model) &&
    isSeedProgress(value.seed) &&
    isReason(value.examplesUnavailable) &&
    value.examples.every(
      (example: unknown) =>
        isObject(example) && isString(example.id) && isString(example.text) && isString(example.language) && isString(example.category) && example.category in categoryKeys,
    )
  )
}

const isSource = (value: unknown) =>
  isObject(value) && ['sourceId', 'title', 'sourceUrl', 'language', 'theme'].every((key) => isString(value[key]))

const isBase = (value: unknown): value is Record<string, unknown> =>
  isObject(value) && isNumber(value.rank) && isNumber(value.id) && isString(value.sourceId) && isString(value.textStart) && isSource(value.source)

const isList = (value: unknown, item: (entry: Record<string, unknown>) => boolean) =>
  isObject(value) && Array.isArray(value.results) && value.results.every((entry: unknown) => isBase(entry) && item(entry))

const isEvaluation = (value: unknown) =>
  value === null ||
  value === undefined ||
  (isObject(value) &&
    isString(value.exampleId) &&
    Array.isArray(value.judgments) &&
    Array.isArray(value.measures) &&
    value.measures.every(
      (measure: unknown) =>
        isObject(measure) &&
        isNumber(measure.precision) &&
        (measure.recall === null || isNumber(measure.recall)) &&
        (measure.reciprocalRank === null || isNumber(measure.reciprocalRank)),
    ))

export const isSearch = (value: unknown): value is SearchResponse =>
  isObject(value) &&
  isNumber(value.k) &&
  isNumber(value.passages) &&
  isString(value.queryProfile) &&
  isObject(value.settings) &&
  isNumber(value.settings.k1) &&
  isNumber(value.settings.b) &&
  isNumber(value.settings.candidates) &&
  isNumber(value.settings.rrfConstant) &&
  isObject(value.timings) &&
  isNumber(value.timings.lexical) &&
  isNumber(value.timings.embedding) &&
  isNumber(value.timings.vector) &&
  isNumber(value.timings.fusion) &&
  isObject(value.lexical) &&
  Array.isArray(value.lexical.searchWords) &&
  Array.isArray(value.lexical.notInCollection) &&
  isList(value.lexical, (entry) => isNumber(entry.score) && Array.isArray(entry.matchedWords)) &&
  isList(value.vector, (entry) => isNumber(entry.distance)) &&
  isList(value.hybrid, (entry) => isNumber(entry.rrfScore) && isNullableRank(entry.lexicalRank) && isNullableRank(entry.vectorRank)) &&
  isEvaluation(value.evaluation) &&
  isReason(value.examplesUnavailable ?? null)

export const getStatus = (signal?: AbortSignal) => post('status', {}, isStatus, signal)
export const prepareDatabase = () => post('setup', {}, isStatus)
/** How often the page reads the progress of a running loading. Tests shorten it. */
export const seedPolling = { intervalMs: 2000 }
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
