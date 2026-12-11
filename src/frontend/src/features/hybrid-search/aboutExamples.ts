// The fixed example of the About text: the RRF figure and the BM25 saturation values. It is not a result of the lab.
// A backend test (HybridSearchAboutExamplesTests) computes every value with the lab's own RRF and BM25 functions; the
// page only formats them.
import examples from './aboutExamples.json'

export interface CombinedItem {
  id: string
  lexicalRank: number | null
  vectorRank: number | null
  /** Each list's value is 1 / denominator, lexical first (60 + the position). */
  denominators: number[]
  score: number
}

export interface AboutExamples {
  rrf: { constant: number; lexical: string[]; vector: string[]; combined: CombinedItem[] }
  saturation: { k1: number; b: number; values: { termFrequency: number; factor: number }[] }
}

export const aboutExamples: AboutExamples = examples
