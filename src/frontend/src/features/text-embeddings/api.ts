import { isObject, postLabRequest } from '@/lib/labApi'
import {
  apiErrorCodes,
  limits,
  textFields,
  type ApiError,
  type RunResult,
  type TextEmbeddingsRequest,
  type TextEmbeddingsResponse,
} from './types'

export const runEndpoint = '/api/labs/text-embeddings/run'

// Half of a UTF-16 pair without its other half. JSON.stringify sends it as an escape that the API's JSON
// reader rejects without saying which text has it, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/

/** Same rule as TextEmbeddingsValidator.HasLoneSurrogate in the backend. */
export const hasLoneSurrogate = (text: string) => loneSurrogate.test(text)

// Blank by .NET's definition (Char.IsWhiteSpace), which the API's String.IsNullOrWhiteSpace uses.
const blank = /^[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]*$/

/** The errors the API would return for these texts, with the same codes, fields and parameters, TextA first. */
export function findTextErrors(request: TextEmbeddingsRequest): ApiError[] {
  return textFields.flatMap((field): ApiError[] => {
    const text = request[field]
    if (blank.test(text)) return [{ code: 'TEXT_REQUIRED', field }]
    if (text.length > limits.maxTextLength) {
      return [{ code: 'TEXT_TOO_LONG', field, parameters: { maxLength: limits.maxTextLength, actual: text.length } }]
    }
    return hasLoneSurrogate(text) ? [{ code: 'INVALID_TEXT', field }] : []
  })
}

const isVector = (value: unknown, length: number): value is number[] =>
  Array.isArray(value) &&
  value.length === length &&
  value.every((item: unknown) => typeof item === 'number' && Number.isFinite(item))

/**
 * Checks that the answer is complete and consistent, so an unexpected one becomes UNKNOWN_ERROR instead of a
 * wrong result. It only verifies the response: the page never calculates a similarity itself.
 */
export function isResponse(value: unknown): value is TextEmbeddingsResponse {
  if (!isObject(value)) return false
  const { model, dimensions, embeddingA, embeddingB, cosineSimilarity } = value
  return (
    typeof model === 'string' &&
    model.length > 0 &&
    typeof dimensions === 'number' &&
    Number.isInteger(dimensions) &&
    dimensions > 0 &&
    isVector(embeddingA, dimensions) &&
    isVector(embeddingB, dimensions) &&
    typeof cosineSimilarity === 'number' &&
    cosineSimilarity >= -1 &&
    cosineSimilarity <= 1
  )
}

/** Sends the exact texts to the real API, which asks the local model for their embeddings. */
export function runTextEmbeddings(request: TextEmbeddingsRequest, signal?: AbortSignal): Promise<RunResult> {
  return postLabRequest({ endpoint: runEndpoint, body: request, errorCodes: apiErrorCodes, isResponse, signal })
}
