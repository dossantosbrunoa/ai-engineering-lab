import { describe, expect, it, vi } from 'vitest'
import { findDocumentErrors, hasUnsupportedUnicode, isResponseFor, runEndpoint, runVectorization } from './api'
import { fixtures } from './testFixtures'

// Invisible characters are built from their numbers, so they can be seen in this file.
const highSurrogate = String.fromCharCode(0xd83d)
const lowSurrogate = String.fromCharCode(0xdc4b)
const uFffe = String.fromCharCode(0xfffe)

// Same cases as VectorizationValidatorTests.UnsupportedCharacter_ReturnsInvalidUnicode in the backend.
describe('hasUnsupportedUnicode', () => {
  it.each([
    ['a lone high surrogate', `a${highSurrogate}b`],
    ['a lone low surrogate', `a${lowSurrogate}`],
    ['a pair in the wrong order', lowSurrogate + highSurrogate],
    ['U+FFFE', `a${uFffe}b`],
  ])('finds %s', (_case, text) => {
    expect(hasUnsupportedUnicode(text)).toBe(true)
  })

  it.each([
    ['an emoji with a skin-tone modifier', 'Hi 👋🏽'],
    ['U+FFFF and U+FEFF', String.fromCharCode(0xffff, 0xfeff)],
    ['Japanese text', '猫が犬を追いかける'],
    ['an empty text', ''],
  ])('accepts %s', (_case, text) => {
    expect(hasUnsupportedUnicode(text)).toBe(false)
  })
})

describe('findDocumentErrors', () => {
  it('reports every document with a problem, with the codes, fields and parameters of the API', () => {
    expect(findDocumentErrors(['ok', 'x'.repeat(61), `a${uFffe}`, highSurrogate, 'x'.repeat(60)])).toEqual([
      { code: 'DOCUMENT_TOO_LONG', field: 'documents[1]', parameters: { index: 1, max: 60, actual: 61 } },
      { code: 'INVALID_UNICODE', field: 'documents[2]', parameters: { index: 2 } },
      { code: 'INVALID_UNICODE', field: 'documents[3]', parameters: { index: 3 } },
    ])
  })

  it('reports one problem per document, the length first, and the blank documents too when it does not send', () => {
    expect(findDocumentErrors([uFffe.repeat(61), '', '   '])).toEqual([
      { code: 'DOCUMENT_TOO_LONG', field: 'documents[0]', parameters: { index: 0, max: 60, actual: 61 } },
      { code: 'DOCUMENT_REQUIRED', field: 'documents[1]', parameters: { index: 1 } },
      { code: 'DOCUMENT_REQUIRED', field: 'documents[2]', parameters: { index: 2 } },
    ])
  })

  it('does not check a long blank document, because the API reports it as blank first', () => {
    expect(findDocumentErrors([' '.repeat(61), '\n'.repeat(70), `${' '.repeat(30)}\t${' '.repeat(30)}`])).toEqual([])
  })

  // .NET's Char.IsWhiteSpace includes U+0085 (next line) but not U+FEFF; JavaScript's trim() does the opposite.
  it('decides what is blank as the API does, not as trim() does', () => {
    const nextLine = String.fromCharCode(0x85)
    const ideographicSpace = String.fromCharCode(0x3000)
    const byteOrderMark = String.fromCharCode(0xfeff)
    expect(findDocumentErrors([nextLine.repeat(61), ideographicSpace.repeat(61), byteOrderMark.repeat(61)])).toEqual([
      { code: 'DOCUMENT_REQUIRED', field: 'documents[0]', parameters: { index: 0 } },
      { code: 'DOCUMENT_REQUIRED', field: 'documents[1]', parameters: { index: 1 } },
      { code: 'DOCUMENT_TOO_LONG', field: 'documents[2]', parameters: { index: 2, max: 60, actual: 61 } },
    ])
  })
})

describe('isResponseFor', () => {
  it.each(Object.entries(fixtures))('accepts the real response of %s', (_name, { request, response }) => {
    expect(isResponseFor(request, response)).toBe(true)
  })

  const { request: countRequest, response: counts } = fixtures.ptBagOfWords
  const { request: pairsRequest, response: pairs } = fixtures.ptPairs
  const { request: tfidfRequest, response: tfidf } = fixtures.ptTfidf

  /** A copy of a list with one item replaced. */
  const replace = <T,>(list: readonly T[], index: number, value: unknown) =>
    list.map((item, i): unknown => (i === index ? value : item))
  const withoutKey = (value: object, key: string) =>
    Object.fromEntries(Object.entries(value).filter(([name]) => name !== key))

  it.each<[string, unknown]>([
    ['null', null],
    ['a list', []],
    ['another strategy', { ...counts, strategy: 'tfidf' }],
    ['a size that was not sent', { ...counts, ngramSize: 2 }],
    ['a missing size', withoutKey(counts, 'ngramSize')],
    ['no vocabulary', { ...counts, vocabulary: null }],
    ['a term that is not text', { ...counts, vocabulary: replace(counts.vocabulary, 0, 1) }],
    ['a repeated term', { ...counts, vocabulary: replace(counts.vocabulary, 0, counts.vocabulary[1]) }],
    ['no vectors', { ...counts, vectors: null }],
    ['a missing vector', { ...counts, vectors: counts.vectors.slice(1) }],
    ['a short vector', { ...counts, vectors: replace(counts.vectors, 0, counts.vectors[0]!.slice(1)) }],
    ['a vector that is not a list', { ...counts, vectors: replace(counts.vectors, 0, 'abcde') }],
    ['a negative count', { ...counts, vectors: replace(counts.vectors, 0, [-1, 0, 1, 2, 3]) }],
    ['a count with decimals', { ...counts, vectors: replace(counts.vectors, 0, [0.5, 0.5, 1, 2, 1]) }],
    ['a count that is text', { ...counts, vectors: replace(counts.vectors, 0, ['1', 0, 1, 2, 1]) }],
    ['TF-IDF counts for a count strategy', { ...counts, termCounts: counts.vectors }],
    ['document frequencies for a count strategy', { ...counts, documentFrequencies: [] }],
    ['IDF values for a count strategy', { ...counts, inverseDocumentFrequencies: [] }],
    ['a property left out instead of null', withoutKey(counts, 'termCounts')],
    ['no metrics', { ...counts, metrics: null }],
    ['a wrong number of documents', { ...counts, metrics: { ...counts.metrics, documentCount: 4 } }],
    ['a wrong vocabulary size', { ...counts, metrics: { ...counts.metrics, vocabularySize: 6 } }],
    ['a wrong number of terms', { ...counts, metrics: { ...counts.metrics, termCount: 12 } }],
    ['a metric that is text', { ...counts, metrics: { ...counts.metrics, termCount: '13' } }],
  ])('rejects %s (counts)', (_case, value) => {
    expect(isResponseFor(countRequest, value)).toBe(false)
  })

  it.each<[string, unknown]>([
    ['no counts', { ...tfidf, termCounts: null }],
    ['no document frequencies', { ...tfidf, documentFrequencies: null }],
    ['no IDF values', { ...tfidf, inverseDocumentFrequencies: null }],
    ['a missing row of counts', { ...tfidf, termCounts: tfidf.termCounts!.slice(1) }],
    ['a count with decimals', { ...tfidf, termCounts: replace(tfidf.termCounts!, 0, [0.5, 0.5, 1, 2, 1]) }],
    ['a missing document frequency', { ...tfidf, documentFrequencies: tfidf.documentFrequencies!.slice(1) }],
    ['a document frequency of zero', { ...tfidf, documentFrequencies: replace(tfidf.documentFrequencies!, 0, 0) }],
    ['a document frequency above the number of documents', { ...tfidf, documentFrequencies: replace(tfidf.documentFrequencies!, 0, 4) }],
    ['a missing IDF', { ...tfidf, inverseDocumentFrequencies: tfidf.inverseDocumentFrequencies!.slice(1) }],
    ['an IDF below 1', { ...tfidf, inverseDocumentFrequencies: replace(tfidf.inverseDocumentFrequencies!, 0, 0.9) }],
    // JSON.parse turns a number that is too large into Infinity.
    ['a weight that is not finite', { ...tfidf, vectors: replace(tfidf.vectors, 0, [JSON.parse('1e999'), 0, 1, 2, 1]) }],
    ['a negative weight', { ...tfidf, vectors: replace(tfidf.vectors, 0, [-1, 0, 1, 2, 1]) }],
    ['a number of terms that is the sum of the weights', { ...tfidf, metrics: { ...tfidf.metrics, termCount: 14 } }],
    // Only the last two checks can find these: the counts, their sum and every other value are valid.
    ['a weight for a count of 0', { ...tfidf, vectors: replace(tfidf.vectors, 0, replace(tfidf.vectors[0]!, 1, 0.5)) }],
    ['a document frequency that does not match the counts', { ...tfidf, documentFrequencies: replace(tfidf.documentFrequencies!, 0, 3) }],
  ])('rejects %s (TF-IDF)', (_case, value) => {
    expect(isResponseFor(tfidfRequest, value)).toBe(false)
  })

  it('rejects the response of another size or of other documents', () => {
    expect(isResponseFor({ ...pairsRequest, ngramSize: 3 }, pairs)).toBe(false)
    expect(isResponseFor({ ...countRequest, documents: ['only one'] }, counts)).toBe(false)
  })
})

describe('runVectorization', () => {
  it('sends the exact request and returns the unmodified response', async () => {
    const { request, response } = fixtures.ptTfidf
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify(response), { status: 200 }))
    vi.stubGlobal('fetch', fetchMock)

    expect(await runVectorization(request)).toEqual({ ok: true, response })
    expect(fetchMock).toHaveBeenCalledWith(runEndpoint, expect.objectContaining({ method: 'POST', body: JSON.stringify(request) }))
  })

  it.each([
    ['a response for another strategy', new Response(JSON.stringify(fixtures.ptBagOfWords.response), { status: 200 }), 'UNKNOWN_ERROR', 200],
    ['a 413 page from a proxy, which is not in the API format', new Response('<html>413</html>', { status: 413 }), 'UNKNOWN_ERROR', 413],
    ['a problem with an unknown code', new Response('{"errors":[{"code":"NEW_CODE"}]}', { status: 400 }), 'UNKNOWN_ERROR', 400],
  ])('turns %s into an unknown error', async (_case, response, code, status) => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(response))

    expect(await runVectorization(fixtures.ptTfidf.request)).toEqual({ ok: false, errors: [{ code, parameters: { status } }] })
  })

  it.each([502, 503, 504])('turns HTTP %i from a proxy into a network error', async (status) => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(new Response('', { status })))

    expect(await runVectorization(fixtures.ptTfidf.request)).toEqual({ ok: false, errors: [{ code: 'NETWORK_ERROR' }] })
  })
})
