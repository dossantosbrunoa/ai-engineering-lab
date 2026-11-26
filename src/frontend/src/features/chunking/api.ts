import { apiErrorCodes, type ApiError, type ApiErrorCode, type ChunkingRequest, type ChunkingResponse, type RunResult } from './types'

export const runEndpoint = '/api/labs/chunking/run'

const isObject = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null

const isKnownCode = (value: unknown): value is ApiErrorCode =>
  typeof value === 'string' && (apiErrorCodes as readonly string[]).includes(value)

function isChunkingResponse(value: unknown): value is ChunkingResponse {
  return isObject(value) && Array.isArray(value.chunks) && isObject(value.metrics) && typeof value.strategy === 'string'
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

/** Sends the request to the real API. The frontend never computes chunks itself. */
export async function runChunking(request: ChunkingRequest, signal?: AbortSignal): Promise<RunResult> {
  let response: Response
  try {
    response = await fetch(runEndpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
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

  if (response.ok && isChunkingResponse(body)) return { ok: true, response: body }

  const errors = response.ok ? [] : parseProblemErrors(body, response.status)
  return errors.length > 0
    ? { ok: false, errors }
    : { ok: false, errors: [{ code: 'UNKNOWN_ERROR', parameters: { status: response.status } }] }
}
