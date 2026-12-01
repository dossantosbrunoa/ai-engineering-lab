import type { ApiError, VectorizationRequest } from './types'

// Compares the form with a request that was sent, to know whether a result or an error is out of date.

/** The same texts in the same order. */
export const sameDocuments = (a: readonly string[], b: readonly string[]) =>
  a.length === b.length && a.every((document, index) => document === b[index])

/** The same strategy and, for N-grams, the same size (it is null for the other strategies). */
export const sameSettings = (a: VectorizationRequest, b: VectorizationRequest) =>
  a.strategy === b.strategy && a.ngramSize === b.ngramSize

/** The zero-based document an error is about, or null when it is not about one submitted document. */
export function documentIndexOf(error: ApiError, request: VectorizationRequest): number | null {
  const index = error.parameters?.index
  return typeof index === 'number' && Number.isInteger(index) && index >= 0 && index < request.documents.length ? index : null
}

/**
 * True while an error is still about what the form holds. An error must never point to a different text:
 * a document error is shown only while the text in that position is the one that was submitted, and the
 * errors about the number of documents, the strategy and the size only while that value is the same.
 * Other errors (for example a network failure) stay until the next run or Clear.
 */
export function isErrorCurrent(error: ApiError, submitted: VectorizationRequest, form: VectorizationRequest): boolean {
  const index = documentIndexOf(error, submitted)
  if (index !== null) return form.documents[index] === submitted.documents[index]

  switch (error.field) {
    case 'documents':
      return form.documents.length === submitted.documents.length
    case 'strategy':
      return form.strategy === submitted.strategy
    case 'ngramSize':
      return form.ngramSize === submitted.ngramSize
    default:
      return true
  }
}
