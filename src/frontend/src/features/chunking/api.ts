import { isObject, postLabRequest } from '@/lib/labApi'
import { apiErrorCodes, type ChunkingRequest, type ChunkingResponse, type RunResult } from './types'

export const runEndpoint = '/api/labs/chunking/run'

function isChunkingResponse(value: unknown): value is ChunkingResponse {
  return isObject(value) && Array.isArray(value.chunks) && isObject(value.metrics) && typeof value.strategy === 'string'
}

/** Sends the request to the real API. The frontend never computes chunks itself. */
export function runChunking(request: ChunkingRequest, signal?: AbortSignal): Promise<RunResult> {
  return postLabRequest({
    endpoint: runEndpoint,
    body: request,
    errorCodes: apiErrorCodes,
    isResponse: isChunkingResponse,
    signal,
  })
}
