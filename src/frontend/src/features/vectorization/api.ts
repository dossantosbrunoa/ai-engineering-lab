import { isObject, postLabRequest } from '@/lib/labApi'
import { apiErrorCodes, limits, type ApiError, type RunResult, type VectorizationRequest, type VectorizationResponse } from './types'

export const runEndpoint = '/api/labs/vectorization/run'

// Half of a UTF-16 pair without its other half. JSON.stringify sends it as an escape that the API's JSON
// reader rejects without saying which document has it, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/
// Valid UTF-16 that the backend cannot normalize safely. Built from its number because it is invisible.
const unsupportedCharacter = String.fromCharCode(0xfffe)

/** Same rule as VectorizationValidator.IsSupportedUnicode, the other way around. */
export const hasUnsupportedUnicode = (text: string) => loneSurrogate.test(text) || text.includes(unsupportedCharacter)

// Blank by .NET's definition: the white-space characters listed for Char.IsWhiteSpace, which the API's
// String.IsNullOrWhiteSpace uses. JavaScript's trim() uses another list: it removes U+FEFF, but not U+0085.
const blank = /^[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]*$/

/**
 * Length and Unicode errors of every document, with the API's codes, fields and parameters, in document order.
 * A blank document is never checked for its length or characters, because the API checks first whether it is
 * blank: a long blank document would otherwise get a different error from the page and from the API. When
 * another document has an error, the request is not sent, so the page also reports the blank documents, as the
 * API would. Otherwise it leaves them to the API.
 */
export function findDocumentErrors(documents: readonly string[]): ApiError[] {
  const errors = documents.map((document, index): ApiError | null => {
    const field = `documents[${index}]`
    if (blank.test(document)) return { code: 'DOCUMENT_REQUIRED', field, parameters: { index } }
    if (document.length > limits.maxDocumentLength) {
      return { code: 'DOCUMENT_TOO_LONG', field, parameters: { index, max: limits.maxDocumentLength, actual: document.length } }
    }
    return hasUnsupportedUnicode(document) ? { code: 'INVALID_UNICODE', field, parameters: { index } } : null
  })
  const found = errors.filter((error): error is ApiError => error !== null)
  return found.some((error) => error.code !== 'DOCUMENT_REQUIRED') ? found : []
}

const isCount = (value: unknown): value is number => typeof value === 'number' && Number.isInteger(value) && value >= 0

const isWeight = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value) && value >= 0

const isListOf = <T>(value: unknown, length: number, isItem: (item: unknown) => item is T): value is T[] =>
  Array.isArray(value) && value.length === length && value.every((item: unknown) => isItem(item))

/** One row per document, with one number per vocabulary term. */
const isMatrixOf = (
  value: unknown,
  documentCount: number,
  vocabularySize: number,
  isItem: (item: unknown) => item is number,
): value is number[][] =>
  isListOf(value, documentCount, (row): row is number[] => isListOf(row, vocabularySize, isItem))

const sum = (rows: number[][]) => rows.reduce((total, row) => total + row.reduce((rowTotal, value) => rowTotal + value, 0), 0)

/**
 * Checks that the response is complete, consistent and about this request, so an unexpected answer becomes
 * UNKNOWN_ERROR instead of a wrong table. It only verifies the response: the page never extracts terms or
 * calculates weights.
 */
export function isResponseFor(request: VectorizationRequest, value: unknown): value is VectorizationResponse {
  if (!isObject(value) || value.strategy !== request.strategy || value.ngramSize !== request.ngramSize) return false

  const { vocabulary, vectors, termCounts, documentFrequencies, inverseDocumentFrequencies, metrics } = value
  const documentCount = request.documents.length

  if (!Array.isArray(vocabulary) || !vocabulary.every((term: unknown) => typeof term === 'string')) return false
  const size = vocabulary.length
  if (new Set<unknown>(vocabulary).size !== size) return false

  let counts: number[][]
  if (request.strategy === 'tfidf') {
    const isDocumentFrequency = (item: unknown): item is number => isCount(item) && item >= 1 && item <= documentCount
    const isIdf = (item: unknown): item is number => isWeight(item) && item >= 1
    if (
      !isMatrixOf(vectors, documentCount, size, isWeight) ||
      !isMatrixOf(termCounts, documentCount, size, isCount) ||
      !isListOf(documentFrequencies, size, isDocumentFrequency) ||
      !isListOf(inverseDocumentFrequencies, size, isIdf)
    ) {
      return false
    }
    // A weight is 0 exactly when its count is 0, and DF is the number of documents that contain the term.
    // Otherwise the table could show a weight while its details say that the count is 0.
    const matchesCounts = termCounts.every((row, document) =>
      row.every((count, position) => (count === 0) === (vectors[document]![position] === 0)),
    )
    const matchesDf = documentFrequencies.every(
      (df, position) => df === termCounts.filter((row) => row[position]! > 0).length,
    )
    if (!matchesCounts || !matchesDf) return false
    counts = termCounts
  } else {
    if (
      !isMatrixOf(vectors, documentCount, size, isCount) ||
      termCounts !== null ||
      documentFrequencies !== null ||
      inverseDocumentFrequencies !== null
    ) {
      return false
    }
    counts = vectors
  }

  return (
    isObject(metrics) &&
    metrics.documentCount === documentCount &&
    metrics.vocabularySize === size &&
    metrics.termCount === sum(counts)
  )
}

/** Sends the exact documents to the real API. The frontend never builds vectors itself. */
export function runVectorization(request: VectorizationRequest, signal?: AbortSignal): Promise<RunResult> {
  return postLabRequest({
    endpoint: runEndpoint,
    body: request,
    errorCodes: apiErrorCodes,
    isResponse: (value): value is VectorizationResponse => isResponseFor(request, value),
    signal,
  })
}
