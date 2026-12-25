// The fixed examples shown by the figures of the About text, one set for each language. The requests and
// responses in aboutExamples.json were recorded from the real local API. `terms` holds each document's terms
// in order, which the API does not return. A backend test (VectorizationAboutExamplesTests) runs
// VectorizationUseCase on every example and checks the terms and the whole response, so the figures cannot
// become different from the algorithm. The page only displays and formats these values.
import type { SupportedLanguage } from '@/i18n/languages'
import recorded from './aboutExamples.json'
import type { Strategy, VectorizationRequest, VectorizationResponse } from './types'

export interface AboutExample {
  /** For each document, its terms in the order of the text, including repetitions. */
  terms: string[][]
  request: VectorizationRequest
  response: VectorizationResponse
}

export const aboutExamples = recorded as unknown as Record<SupportedLanguage, Record<Strategy, AboutExample>>

/** Letters, because the experiment already uses numbers for its own documents. */
export const exampleLetters = ['A', 'B', 'C'] as const
