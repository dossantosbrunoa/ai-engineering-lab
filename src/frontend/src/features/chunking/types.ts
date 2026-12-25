// Mirrors the backend contracts in src/backend/AiEngineeringLab.Api/Features/Chunking/ChunkingContracts.cs and src/backend/AiEngineeringLab.Domain/Chunking.
// All lengths and offsets are UTF-16 code units, the same unit as String.prototype.length.

export const strategies = ['fixed', 'paragraph', 'sentence'] as const
export type Strategy = (typeof strategies)[number]

export interface ChunkingRequest {
  text: string
  strategy: Strategy
  chunkSize: number | null
  overlap: number | null
}

export interface Chunk {
  index: number
  start: number
  end: number
  length: number
  overlapWithPrevious: number
  endsMidWord: boolean
  content: string
}

export interface ChunkingMetrics {
  textLength: number
  chunkCount: number
  totalChunkLength: number
  coveredLength: number
  uncoveredLength: number
  repeatedLength: number
  redundancyRatio: number
  minChunkLength: number
  maxChunkLength: number
  averageChunkLength: number
  midWordCuts: number
}

export interface ChunkingResponse {
  strategy: Strategy
  configuration: { chunkSize: number | null; overlap: number | null }
  countingUnit: string
  chunks: Chunk[]
  metrics: ChunkingMetrics
}

/** A request together with the unmodified response it produced. */
export interface ChunkingRun {
  request: ChunkingRequest
  response: ChunkingResponse
}

// Stable codes from the API, plus three that only the frontend produces
// (NOT_A_WHOLE_NUMBER, NETWORK_ERROR and UNKNOWN_ERROR).
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'STRATEGY_REQUIRED',
  'STRATEGY_UNSUPPORTED',
  'CHUNK_SIZE_REQUIRED',
  'CHUNK_SIZE_OUT_OF_RANGE',
  'OVERLAP_OUT_OF_RANGE',
  'TOO_MANY_CHUNKS',
  'NOT_A_WHOLE_NUMBER',
  'NETWORK_ERROR',
  'UNKNOWN_ERROR',
] as const
export type ApiErrorCode = (typeof apiErrorCodes)[number]

export interface ApiError {
  code: ApiErrorCode
  field?: string | null
  parameters?: Record<string, unknown> | null
}

export type RunResult = { ok: true; response: ChunkingResponse } | { ok: false; errors: ApiError[] }
