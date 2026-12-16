import { isObject, postLabRequest } from '@/lib/labApi'
import {
  apiErrorCodes,
  limits,
  selections,
  type ApiError,
  type InferenceForm,
  type InferenceRequest,
  type InferenceResponse,
  type RunResult,
} from './types'

export const runEndpoint = '/api/labs/language-model-inference/run'

// Half of a UTF-16 pair without its other half. JSON.stringify sends it as an escape that the API's JSON reader
// rejects without naming the field, so the page checks it first.
const loneSurrogate = /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/

// Blank by .NET's definition (Char.IsWhiteSpace), which the API's String.IsNullOrWhiteSpace uses.
const blank = /^[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]*$/

/**
 * The request for a form, or the errors the API would return for it, with the same codes, fields and parameters
 * (LanguageModelInferenceValidator). Only values the learner can type are checked here; the selects offer valid
 * values only.
 */
export function buildRequest(form: InferenceForm): { request: InferenceRequest } | { errors: ApiError[] } {
  const errors: ApiError[] = []
  const { text } = form
  if (blank.test(text)) errors.push({ code: 'TEXT_REQUIRED', field: 'text' })
  else if (text.length > limits.maxTextLength) {
    errors.push({ code: 'TEXT_TOO_LONG', field: 'text', parameters: { max: limits.maxTextLength, actual: text.length } })
  } else if (loneSurrogate.test(text)) errors.push({ code: 'INVALID_TEXT', field: 'text' })

  const sampling = form.selection === 'sampling'
  const seed = /^\d+$/.test(form.seed.trim()) ? Number(form.seed.trim()) : Number.NaN
  if (sampling && !(Number.isSafeInteger(seed) && seed >= limits.minSeed && seed <= limits.maxSeed)) {
    errors.push({ code: 'SEED_OUT_OF_RANGE', field: 'seed', parameters: { min: limits.minSeed, max: limits.maxSeed } })
  }

  if (errors.length > 0) return { errors }
  return {
    request: {
      text,
      selection: form.selection,
      temperature: sampling ? form.temperature : null,
      seed: sampling ? seed : null,
      maxNewTokens: form.maxNewTokens,
    },
  }
}

/** True when a form would send the same request as the one a result was produced with. */
export function sameRequest(form: InferenceForm, input: InferenceResponse['input']): boolean {
  const built = buildRequest(form)
  if (!('request' in built)) return false
  const request = built.request
  return (
    request.text === input.text &&
    request.selection === input.selection &&
    request.temperature === input.temperature &&
    request.seed === input.seed &&
    request.maxNewTokens === input.maxNewTokens
  )
}

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)
const isNullableNumber = (value: unknown) => value === null || isNumber(value)
const isBytes = (value: unknown) => value === null || (Array.isArray(value) && value.every((item) => Number.isInteger(item)))

const isCandidate = (value: unknown) =>
  isObject(value) &&
  typeof value.text === 'string' &&
  isBytes(value.bytes) &&
  isNumber(value.logProbability) &&
  isNumber(value.probability)

const isStep = (value: unknown, index: number) =>
  isObject(value) &&
  value.index === index &&
  isCandidate(value) &&
  Array.isArray(value.candidates) &&
  value.candidates.every(isCandidate) &&
  (value.selectedRank === null ||
    (Number.isInteger(value.selectedRank) && (value.selectedRank as number) >= 0 && (value.selectedRank as number) < value.candidates.length)) &&
  isNullableNumber(value.otherProbability) &&
  Array.isArray(value.warnings) &&
  value.warnings.every((warning) => typeof warning === 'string')

/**
 * Checks that the answer is complete and consistent, so an unexpected one becomes UNKNOWN_ERROR instead of a wrong
 * result. It only verifies the response: the page never calculates probabilities itself.
 */
export function isResponse(value: unknown): value is InferenceResponse {
  if (!isObject(value)) return false
  const { input, settings, model, steps } = value
  return (
    isObject(input) &&
    typeof input.text === 'string' &&
    (selections as readonly unknown[]).includes(input.selection) &&
    isNullableNumber(input.temperature) &&
    isNullableNumber(input.seed) &&
    isNumber(input.maxNewTokens) &&
    isObject(settings) &&
    ['temperature', 'seed', 'maxNewTokens', 'topLogprobs', 'topK', 'topP', 'minP', 'repeatPenalty', 'contextLength'].every((key) =>
      isNumber(settings[key]),
    ) &&
    isObject(model) &&
    typeof model.tag === 'string' &&
    (model.digest === null || typeof model.digest === 'string') &&
    typeof model.evaluatedDigest === 'string' &&
    typeof model.validated === 'boolean' &&
    typeof value.generatedText === 'string' &&
    Array.isArray(steps) &&
    steps.every(isStep) &&
    Array.isArray(value.traceWarnings) &&
    value.traceWarnings.every((warning) => typeof warning === 'string') &&
    ['length', 'stop', 'unknown'].includes(value.stopReason as string) &&
    (value.reportedStopReason === null || typeof value.reportedStopReason === 'string') &&
    ['generatedTokenCount', 'promptTokenCount', 'totalDurationSeconds', 'loadDurationSeconds'].every((key) =>
      isNullableNumber(value[key]),
    )
  )
}

/** Sends the exact text and settings to the real API, which asks the local model for one generation. */
export function runInference(request: InferenceRequest, signal?: AbortSignal): Promise<RunResult> {
  return postLabRequest({ endpoint: runEndpoint, body: request, errorCodes: apiErrorCodes, isResponse, signal })
}
