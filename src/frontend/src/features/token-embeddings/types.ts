import type { LabApiError, LabRunResult } from '@/lib/labApi'

// The API contract of LAB-007 (docs/labs/LAB-007-token-embeddings-contextualization.md, "Endpoints and contract").

export interface ModelIdentity {
  name: string
  revision: string
  layersRun: number
  layersTotal: number
  dimension: number
}

export interface Token {
  position: number
  id: number
  /** The token's text, or null when it holds only part of a character. */
  value: string | null
}

export interface Sentence {
  /** The NFC-normalized text the tokens refer to. */
  text: string
  tokens: Token[]
}

export interface TokenizeResponse {
  model: ModelIdentity
  a: Sentence
  b: Sentence
  maxTokens: number
}

export interface CompareRowsResponse {
  model: ModelIdentity
  tokenA: Token
  tokenB: Token
  previewA: number[]
  previewB: number[]
  /** The last 3 numbers of each row. */
  tailA: number[]
  tailB: number[]
  cosine: number | null
  zeroVector: boolean
  exactlyIdentical: boolean
  maxAbsDifference: number
}

export interface StateComparison {
  /** 0 = table row, 1..8 = after layer n. */
  state: number
  cosine: number | null
  exactlyIdentical: boolean
  maxAbsDifference: number
  referenceCosine: number | null
}

export interface RunLayersResponse {
  model: ModelIdentity
  tokenA: Token
  tokenB: Token
  /** A token of sentence A with a different ID, or null when there is none. */
  reference: Token | null
  states: StateComparison[]
}

export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'TOO_MANY_TOKENS',
  'POSITION_OUT_OF_RANGE',
  'POSITION_ZERO_NOT_ALLOWED',
  'TOKEN_IDS_DIFFER',
  'MODEL_FILES_MISSING',
  'MODEL_FILES_INVALID',
  'OPERATION_BUSY',
  'COMPUTATION_TIMEOUT',
  'TOKEN_EMBEDDINGS_FAILED',
] as const

export type ApiErrorCode = (typeof apiErrorCodes)[number] | 'NETWORK_ERROR' | 'UNKNOWN_ERROR'
export type ApiError = LabApiError<ApiErrorCode>
export type Result<Response> = LabRunResult<Response, (typeof apiErrorCodes)[number]>

export type SentenceKey = 'a' | 'b'
