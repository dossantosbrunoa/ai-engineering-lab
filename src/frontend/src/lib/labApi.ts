// Shared by the labs' API clients: sends a JSON request and reads the stable error list. Each lab keeps its
// own endpoint, error codes, messages and response checks.

/** Codes that only the frontend produces. Every lab's list of error codes includes them. */
export type ClientErrorCode = 'NETWORK_ERROR' | 'UNKNOWN_ERROR'

export interface LabApiError<Code extends string> {
  code: Code
  field?: string | null
  parameters?: Record<string, unknown> | null
}

export type LabRunResult<Response, Code extends string> =
  | { ok: true; response: Response }
  | { ok: false; errors: LabApiError<Code | ClientErrorCode>[] }

interface LabRequestOptions<Response, Code extends string> {
  endpoint: string
  body: unknown
  /** The error codes the lab can translate; any other code becomes UNKNOWN_ERROR. */
  errorCodes: readonly Code[]
  /** Checks a successful answer, so an unexpected one becomes UNKNOWN_ERROR instead of a broken page. */
  isResponse: (value: unknown) => value is Response
  signal?: AbortSignal | undefined
}

export const isObject = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null

/** Reads the stable error list from RFC 7807 problem details; unknown codes become UNKNOWN_ERROR. */
function parseProblemErrors<Code extends string>(
  body: unknown,
  status: number,
  errorCodes: readonly Code[],
): LabApiError<Code | ClientErrorCode>[] {
  if (!isObject(body) || !Array.isArray(body.errors)) return []

  const isKnownCode = (value: unknown): value is Code =>
    typeof value === 'string' && (errorCodes as readonly string[]).includes(value)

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

/**
 * Sends a POST with a JSON body to the real API. It throws only when the request is aborted before the
 * answer starts. An abort while the answer is being read returns UNKNOWN_ERROR instead, so callers that
 * abort requests must also check `signal.aborted` after awaiting this function.
 */
export async function postLabRequest<Response, Code extends string>({
  endpoint,
  body,
  errorCodes,
  isResponse,
  signal,
}: LabRequestOptions<Response, Code>): Promise<LabRunResult<Response, Code>> {
  let response: globalThis.Response
  try {
    response = await fetch(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
      signal,
    })
  } catch (error) {
    if (signal?.aborted) throw error
    return { ok: false, errors: [{ code: 'NETWORK_ERROR' }] }
  }

  const answer: unknown = await response.json().catch(() => null)

  if (response.ok && isResponse(answer)) return { ok: true, response: answer }

  const errors = response.ok ? [] : parseProblemErrors(answer, response.status, errorCodes)

  // A proxy (Vite or nginx) answers 502/503/504 without a problem body when the API process is not running.
  // The API itself also uses these statuses for a local service it depends on (for example Ollama), and then
  // sends its own error codes, which the lab can explain better.
  if ([502, 503, 504].includes(response.status) && !errors.some((error) => error.code !== 'UNKNOWN_ERROR')) {
    return { ok: false, errors: [{ code: 'NETWORK_ERROR' }] }
  }

  return errors.length > 0
    ? { ok: false, errors }
    : { ok: false, errors: [{ code: 'UNKNOWN_ERROR', parameters: { status: response.status } }] }
}
