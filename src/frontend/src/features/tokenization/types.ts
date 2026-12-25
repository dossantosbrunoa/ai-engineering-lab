// Mirrors src/backend/AiEngineeringLab.Api/Features/Tokenization/TokenizationContracts.cs and src/backend/AiEngineeringLab.Domain/Tokenization.
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.

export interface TokenizationRequest {
  text: string
}

export interface Token {
  /** Zero-based position in the token sequence (not an offset in the text). */
  index: number
  /** The actual vocabulary ID. */
  id: number
  /** Exact text of the token, or null when it holds only part of a character. */
  value: string | null
}

export interface TokenizationResponse {
  tokenizer: string
  encoding: string
  countingUnit: 'utf16-code-unit'
  tokens: Token[]
  metrics: {
    textLength: number
    tokenCount: number
  }
}

/** The exact text that was sent, together with the unmodified response it produced. */
export interface TokenizationRun {
  submittedText: string
  response: TokenizationResponse
}

// Stable codes from the API, plus two that only the frontend produces (NETWORK_ERROR and UNKNOWN_ERROR).
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'INVALID_UNICODE',
  'TOKENIZATION_FAILED',
  'NETWORK_ERROR',
  'UNKNOWN_ERROR',
] as const
export type ApiErrorCode = (typeof apiErrorCodes)[number]

export interface ApiError {
  code: ApiErrorCode
  field?: string | null
  parameters?: Record<string, unknown> | null
}

/** The errors of one run, together with the exact text that was submitted. */
export interface TokenizationFailure {
  submittedText: string
  errors: ApiError[]
}

export type RunResult = { ok: true; response: TokenizationResponse } | { ok: false; errors: ApiError[] }
