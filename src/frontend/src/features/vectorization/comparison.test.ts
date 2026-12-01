import { describe, expect, it } from 'vitest'
import { documentIndexOf, isErrorCurrent, sameDocuments, sameSettings } from './comparison'
import { findSample, initialSample, parseSample, samples } from './samples'
import type { ApiError, VectorizationRequest } from './types'

const base: VectorizationRequest = { documents: ['a', 'b'], strategy: 'bagOfWords', ngramSize: null }
const pairs: VectorizationRequest = { ...base, strategy: 'ngrams', ngramSize: 2 }

describe('sameDocuments', () => {
  it.each([
    [true, ['a', 'b']],
    [false, ['a', 'b', 'c']],
    [false, ['a']],
    [false, ['b', 'a']], // A different order is a change.
    [false, ['a', 'b ']],
  ])('is %s for %j', (expected, documents) => {
    expect(sameDocuments(base.documents, documents)).toBe(expected)
  })
})

describe('sameSettings', () => {
  it('compares the strategy and the size, but not the documents', () => {
    expect(sameSettings(base, { ...base, documents: [] })).toBe(true)
    expect(sameSettings(base, { ...base, strategy: 'tfidf' })).toBe(false)
    expect(sameSettings(pairs, { ...pairs, ngramSize: 3 })).toBe(false)
    expect(sameSettings(base, pairs)).toBe(false)
  })
})

describe('isErrorCurrent', () => {
  const documentError: ApiError = { code: 'DOCUMENT_REQUIRED', field: 'documents[1]', parameters: { index: 1 } }

  it('keeps a document error only while the text in that position is the submitted one', () => {
    expect(isErrorCurrent(documentError, base, base)).toBe(true)
    expect(isErrorCurrent(documentError, base, { ...base, documents: ['changed', 'b'] })).toBe(true)
    expect(isErrorCurrent(documentError, base, { ...base, documents: ['a', 'changed'] })).toBe(false)
    expect(isErrorCurrent(documentError, base, { ...base, documents: ['b'] })).toBe(false) // Document 1 was removed.
    // Another document with the same text took the position: what the error says is still true.
    expect(isErrorCurrent(documentError, { ...base, documents: ['a', 'b', 'b'] }, base)).toBe(true)
  })

  it('keeps the other field errors only while their value is the same', () => {
    const listError: ApiError = { code: 'TOO_MANY_DOCUMENTS', field: 'documents', parameters: { max: 6, actual: 7 } }
    expect(isErrorCurrent(listError, base, { ...base, documents: ['x', 'y'] })).toBe(true)
    expect(isErrorCurrent(listError, base, { ...base, documents: ['x'] })).toBe(false)

    const strategyError: ApiError = { code: 'STRATEGY_REQUIRED', field: 'strategy' }
    expect(isErrorCurrent(strategyError, base, { ...base, documents: [] })).toBe(true)
    expect(isErrorCurrent(strategyError, base, pairs)).toBe(false)

    const sizeError: ApiError = { code: 'NGRAM_SIZE_OUT_OF_RANGE', field: 'ngramSize' }
    expect(isErrorCurrent(sizeError, pairs, { ...pairs, documents: [] })).toBe(true)
    expect(isErrorCurrent(sizeError, pairs, { ...pairs, ngramSize: 3 })).toBe(false)
  })

  it('keeps errors that are not about a field', () => {
    expect(isErrorCurrent({ code: 'NETWORK_ERROR' }, base, { documents: [], strategy: 'tfidf', ngramSize: null })).toBe(true)
  })

  it('does not link an error to a document that was not submitted', () => {
    for (const index of [2, -1, 0.5, '1', undefined]) {
      expect(documentIndexOf({ code: 'DOCUMENT_REQUIRED', parameters: { index } }, base)).toBeNull()
    }
    // It stays visible as a general error instead of disappearing.
    expect(isErrorCurrent({ code: 'DOCUMENT_REQUIRED', field: 'documents[9]', parameters: { index: 9 } }, base, pairs)).toBe(true)
  })
})

describe('samples', () => {
  it('chooses the first sample from the interface language', () => {
    expect(initialSample('pt-BR').id).toBe('portuguese')
    expect(initialSample('en-US').id).toBe('english')
    expect(initialSample(undefined).id).toBe('english')
  })

  it('finds a sample only when every document is the same, in the same order', () => {
    const [portuguese] = samples
    expect(findSample([...portuguese.documents])?.id).toBe('portuguese')
    expect(findSample([...portuguese.documents].reverse())).toBeUndefined()
    expect(findSample([...portuguese.documents, 'dorme'])).toBeUndefined()
  })

  it.each(['{}', '"text"', '[1]', '["a", null]'])('rejects a sample file that is not a list of texts: %s', (file) => {
    expect(() => parseSample(file)).toThrow()
  })
})
