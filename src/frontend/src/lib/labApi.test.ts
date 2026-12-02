import { afterEach, describe, expect, it, vi } from 'vitest'
import { postLabRequest } from './labApi'

const errorCodes = ['SERVICE_DOWN'] as const

const send = () =>
  postLabRequest({
    endpoint: '/api/labs/example/run',
    body: {},
    errorCodes,
    isResponse: (value): value is { ok: true } => typeof value === 'object' && value !== null,
  })

const problem = (status: number, code: string) =>
  new Response(JSON.stringify({ type: 'x', title: 'x', status, errors: [{ code, field: null, parameters: { model: 'm' } }] }), {
    status,
    headers: { 'Content-Type': 'application/problem+json' },
  })

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('postLabRequest with 502, 503 and 504', () => {
  it.each([502, 503, 504])('returns the API error code of HTTP %i when the body has one the lab knows', async (status) => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(problem(status, 'SERVICE_DOWN')))

    expect(await send()).toEqual({ ok: false, errors: [{ code: 'SERVICE_DOWN', field: null, parameters: { model: 'm' } }] })
  })

  it.each([
    ['an empty body', () => new Response('', { status: 502 })],
    ['an HTML page from the proxy', () => new Response('<html>Bad Gateway</html>', { status: 503 })],
    ['a problem with a code the lab does not know', () => problem(504, 'OTHER_CODE')],
  ])('returns a network error for %s', async (_case, response) => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(response()))

    expect(await send()).toEqual({ ok: false, errors: [{ code: 'NETWORK_ERROR' }] })
  })
})
