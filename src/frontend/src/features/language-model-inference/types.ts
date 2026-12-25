// Mirrors src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/LanguageModelInferenceContracts.cs
// and src/backend/AiEngineeringLab.Domain/LanguageModelInference.
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.
import type { ClientErrorCode, LabApiError, LabRunResult } from '@/lib/labApi'

// Must match LanguageModelInferenceValidator in the backend. The API is authoritative.
export const limits = {
  maxTextLength: 300,
  minSeed: 0,
  maxSeed: 2147483647,
  minNewTokens: 1,
  maxNewTokens: 16,
} as const

/** The temperatures offered for sampling: 0.1 to 1.0 in steps of 0.1. */
export const temperatures = [0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1.0] as const

export const defaults = { temperature: 0.6, seed: '42', maxNewTokens: 8 } as const

export const selections = ['greedy', 'sampling'] as const
export type Selection = (typeof selections)[number]

/** What the form holds. The seed stays a string while it is typed, so an invalid value can be reported. */
export interface InferenceForm {
  text: string
  selection: Selection
  temperature: number
  seed: string
  maxNewTokens: number
}

/** The JSON body sent to the API. Greedy selection sends no temperature or seed. */
export interface InferenceRequest {
  text: string
  selection: Selection
  temperature: number | null
  seed: number | null
  maxNewTokens: number
}

export interface InferenceCandidate {
  text: string
  bytes: number[] | null
  logProbability: number
  /** exp(logProbability), not rounded. */
  probability: number
}

export const stepWarnings = ['replacementCharacter', 'emptyPiece', 'ambiguousSelection', 'invalidProbability'] as const
export type StepWarning = (typeof stepWarnings)[number]

export interface InferenceStep {
  index: number
  text: string
  bytes: number[] | null
  logProbability: number
  probability: number
  candidates: InferenceCandidate[]
  /** Position among the candidates; null when outside the list or when it cannot be told apart. */
  selectedRank: number | null
  /** The probability of the tokens not shown; null when the step's numbers are invalid. */
  otherProbability: number | null
  warnings: string[]
}

export interface InferenceResponse {
  input: { text: string; selection: Selection; temperature: number | null; seed: number | null; maxNewTokens: number }
  settings: {
    temperature: number
    seed: number
    maxNewTokens: number
    topLogprobs: number
    topK: number
    topP: number
    minP: number
    repeatPenalty: number
    contextLength: number
  }
  model: { tag: string; digest: string | null; evaluatedDigest: string; validated: boolean }
  generatedText: string
  steps: InferenceStep[]
  traceWarnings: string[]
  stopReason: 'length' | 'stop' | 'unknown'
  reportedStopReason: string | null
  generatedTokenCount: number | null
  promptTokenCount: number | null
  totalDurationSeconds: number | null
  loadDurationSeconds: number | null
}

/** A completed run: the response together with a page-local id used as a React key. */
export interface InferenceRun {
  id: number
  response: InferenceResponse
}

// Stable codes from the API. NETWORK_ERROR and UNKNOWN_ERROR are produced by the frontend.
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'INVALID_TEXT',
  'SELECTION_UNSUPPORTED',
  'TEMPERATURE_OUT_OF_RANGE',
  'SEED_OUT_OF_RANGE',
  'MAX_NEW_TOKENS_OUT_OF_RANGE',
  'OPERATION_BUSY',
  'INFERENCE_SERVICE_UNAVAILABLE',
  'INFERENCE_MODEL_NOT_AVAILABLE',
  'INFERENCE_TIMEOUT',
  'INVALID_INFERENCE_RESPONSE',
  'INFERENCE_FAILED',
  'LANGUAGE_MODEL_INFERENCE_FAILED',
] as const

export type ApiErrorCode = (typeof apiErrorCodes)[number] | ClientErrorCode
export type ApiError = LabApiError<ApiErrorCode>
export type RunResult = LabRunResult<InferenceResponse, (typeof apiErrorCodes)[number]>

/** Locale-specific examples (LAB-008 "Inputs and parameters"). They fill the text box only; they never run the model. */
export const examples: Record<'en-US' | 'pt-BR', readonly string[]> = {
  'en-US': ['The sky is', 'The dog is a', 'Once upon a time, in a small village,'],
  'pt-BR': ['O céu é', 'O cachorro é um', 'Era uma vez, em uma pequena vila,'],
}
