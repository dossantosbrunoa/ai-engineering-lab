// Mirrors src/backend/AiEngineeringLab.Api/Features/Vectorization/VectorizationContracts.cs and src/backend/AiEngineeringLab.Domain/Vectorization.
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.
import type { LabApiError, LabRunResult } from '@/lib/labApi'

export const strategies = ['bagOfWords', 'ngrams', 'tfidf'] as const
export type Strategy = (typeof strategies)[number]

export const ngramSizes = [2, 3] as const
export type NgramSize = (typeof ngramSizes)[number]

// Must match VectorizationValidator in the backend. The API is authoritative.
export const limits = { minDocuments: 1, maxDocuments: 6, maxDocumentLength: 60 } as const

export interface VectorizationRequest {
  documents: readonly string[]
  strategy: Strategy
  /** Only N-grams uses a size; null for the other strategies. */
  ngramSize: NgramSize | null
}

/** Every property is always present; the ones that do not apply to the strategy are null. */
export interface VectorizationResponse {
  strategy: Strategy
  ngramSize: NgramSize | null
  /** In ordinal order (never sorted again here). The index of a term is its position in every vector. */
  vocabulary: string[]
  /** One vector per submitted document, in order: counts, or TF-IDF weights. */
  vectors: number[][]
  /** TF-IDF only, with the same shape as `vectors`. */
  termCounts: number[][] | null
  /** TF-IDF only, aligned with `vocabulary`. */
  documentFrequencies: number[] | null
  /** TF-IDF only, aligned with `vocabulary`. */
  inverseDocumentFrequencies: number[] | null
  metrics: {
    documentCount: number
    vocabularySize: number
    termCount: number
  }
}

/** The exact request that was sent, together with the unmodified response it produced. */
export interface VectorizationRun {
  /** Different for every successful run; used as a React key. It is never sent to the API. */
  id: number
  request: VectorizationRequest
  response: VectorizationResponse
}

// Stable codes from the API, plus two that only the frontend produces (NETWORK_ERROR and UNKNOWN_ERROR).
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'DOCUMENTS_REQUIRED',
  'TOO_MANY_DOCUMENTS',
  'DOCUMENT_REQUIRED',
  'DOCUMENT_TOO_LONG',
  'INVALID_UNICODE',
  'STRATEGY_REQUIRED',
  'STRATEGY_UNSUPPORTED',
  'NGRAM_SIZE_REQUIRED',
  'NGRAM_SIZE_OUT_OF_RANGE',
  'VECTORIZATION_FAILED',
  'NETWORK_ERROR',
  'UNKNOWN_ERROR',
] as const
export type ApiErrorCode = (typeof apiErrorCodes)[number]

export type ApiError = LabApiError<ApiErrorCode>

/** The errors of one run, together with the exact request they are about. */
export interface VectorizationFailure {
  request: VectorizationRequest
  errors: ApiError[]
}

export type RunResult = LabRunResult<VectorizationResponse, ApiErrorCode>
