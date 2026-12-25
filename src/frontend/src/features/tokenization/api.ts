import { isObject, postLabRequest } from '@/lib/labApi'
import { apiErrorCodes, type RunResult, type TokenizationResponse } from './types'

export const runEndpoint = '/api/labs/tokenization/run'

// Half of a UTF-16 pair without its other half (same rule as Utf16Text.HasLoneSurrogate in the backend).
// JSON.stringify sends it as an escape that the API's JSON reader rejects, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/
export const hasLoneSurrogate = (text: string) => loneSurrogate.test(text)

const isInteger = (value: unknown): value is number => typeof value === 'number' && Number.isInteger(value)

const isToken = (value: unknown) =>
  isObject(value) && isInteger(value.index) && isInteger(value.id) && (value.value === null || typeof value.value === 'string')

/** Checks the whole shape, so an unexpected answer becomes UNKNOWN_ERROR instead of a broken page. */
function isTokenizationResponse(value: unknown): value is TokenizationResponse {
  return (
    isObject(value) &&
    typeof value.tokenizer === 'string' &&
    typeof value.encoding === 'string' &&
    value.countingUnit === 'utf16-code-unit' &&
    Array.isArray(value.tokens) &&
    value.tokens.every(isToken) &&
    // `index` is the React key and the position shown to the learner: it must run 0, 1, 2, …
    value.tokens.every((token: Record<string, unknown>, position) => token.index === position) &&
    isObject(value.metrics) &&
    isInteger(value.metrics.textLength) &&
    isInteger(value.metrics.tokenCount) &&
    value.metrics.tokenCount === value.tokens.length
  )
}

/** Sends the exact text to the real API. The frontend never tokenizes text itself. */
export function runTokenization(text: string, signal?: AbortSignal): Promise<RunResult> {
  return postLabRequest({
    endpoint: runEndpoint,
    body: { text },
    errorCodes: apiErrorCodes,
    isResponse: isTokenizationResponse,
    signal,
  })
}
