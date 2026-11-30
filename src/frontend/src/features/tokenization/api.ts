import { apiErrorCodes, type ApiError, type ApiErrorCode, type RunResult, type TokenizationResponse } from './types'

export const runEndpoint = '/api/labs/tokenization/run'

// Half of a UTF-16 pair without its other half (same rule as TokenizationValidator.IsWellFormedUtf16).
// JSON.stringify sends it as an escape that the API's JSON reader rejects, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/
export const hasLoneSurrogate = (text: string) => loneSurrogate.test(text)

const isObject = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null

const isKnownCode = (value: unknown): value is ApiErrorCode =>
  typeof value === 'string' && (apiErrorCodes as readonly string[]).includes(value)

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

/** Reads the stable error list from RFC 7807 problem details; unknown codes become UNKNOWN_ERROR. */
function parseProblemErrors(body: unknown, status: number): ApiError[] {
  if (!isObject(body) || !Array.isArray(body.errors)) return []

  return body.errors.filter(isObject).map((error) =>
    isKnownCode(error.code)
      ? {
          code: error.code,
          field: typeof error.field === 'string' ? error.field : null,
          parameters: isObject(error.parameters) ? error.parameters : null,
        }
      : { code: 'UNKNOWN_ERROR', parameters: { status } },
  )
}

/** Sends the exact text to the real API. The frontend never tokenizes text itself. */
export async function runTokenization(text: string, signal?: AbortSignal): Promise<RunResult> {
  let response: Response
  try {
    response = await fetch(runEndpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text }),
      signal,
    })
  } catch (error) {
    if (signal?.aborted) throw error
    return { ok: false, errors: [{ code: 'NETWORK_ERROR' }] }
  }

  // A proxy (Vite or nginx) answers 502/503/504 when the API process is not running.
  if ([502, 503, 504].includes(response.status)) {
    return { ok: false, errors: [{ code: 'NETWORK_ERROR' }] }
  }

  const body: unknown = await response.json().catch(() => null)

  if (response.ok && isTokenizationResponse(body)) return { ok: true, response: body }

  const errors = response.ok ? [] : parseProblemErrors(body, response.status)
  return errors.length > 0
    ? { ok: false, errors }
    : { ok: false, errors: [{ code: 'UNKNOWN_ERROR', parameters: { status: response.status } }] }
}
