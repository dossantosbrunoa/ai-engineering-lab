// Mirrors src/backend/AiEngineeringLab.Api/Features/TextEmbeddings (Endpoints/TextEmbeddingsContracts.cs and Domain/).
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.
import type { ClientErrorCode, LabApiError, LabRunResult } from '@/lib/labApi'

// Must match TextEmbeddingsValidator in the backend. The API is authoritative.
export const limits = { maxTextLength: 600 } as const

/** The model configured in the backend (appsettings.json, TextEmbeddings:Model). Shown before the first run. */
export const modelName = 'embeddinggemma:300m-qat-q4_0'

/**
 * How many values of each vector the result shows before the ellipsis and the last value. 22 + 2 = 24 cells, which
 * fill complete rows of 3, 4 or 6 cells (see ResultView). The full vectors stay in the API response.
 */
export const previewLength = 22

export interface TextEmbeddingsRequest {
  textA: string
  textB: string
}

export interface TextEmbeddingsResponse {
  model: string
  dimensions: number
  /** The model's vector for textA, unchanged (not rounded). */
  embeddingA: number[]
  /** The model's vector for textB, unchanged (not rounded). */
  embeddingB: number[]
  /** Signed, from -1 to 1, not rounded. */
  cosineSimilarity: number
}

/** The exact request that was sent, together with the unmodified response it produced. */
export interface TextEmbeddingsRun {
  /** Different for every successful run; used as a React key. It is never sent to the API. */
  id: number
  request: TextEmbeddingsRequest
  response: TextEmbeddingsResponse
}

// Stable codes from the API. NETWORK_ERROR and UNKNOWN_ERROR are produced by the frontend.
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'INVALID_TEXT',
  'EMBEDDING_SERVICE_UNAVAILABLE',
  'EMBEDDING_MODEL_NOT_AVAILABLE',
  'EMBEDDING_TIMEOUT',
  'INVALID_EMBEDDING_RESPONSE',
  'EMBEDDING_FAILED',
] as const

export type ApiErrorCode = (typeof apiErrorCodes)[number] | ClientErrorCode
export type ApiError = LabApiError<ApiErrorCode>
export type RunResult = LabRunResult<TextEmbeddingsResponse, (typeof apiErrorCodes)[number]>

/** The request that failed and its errors, so errors can be hidden once the learner changes that text. */
export interface TextEmbeddingsFailure {
  request: TextEmbeddingsRequest
  errors: ApiError[]
}

export const textFields = ['textA', 'textB'] as const
export type TextField = (typeof textFields)[number]
