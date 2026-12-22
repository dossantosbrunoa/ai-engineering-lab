// The fixed examples shown by the figures of the About text. The greedy and sampling figures show the first steps of
// real greedy runs of this lab, recorded on 2026-12-16 (see the LAB-008 specification, "Figures"); the inference-path
// figure (`path`) is an illustrative question and answer with made-up numbers. A backend test
// (LanguageModelInferenceAboutExamplesTests) checks every probability and remainder with the lab's own trace mapper,
// so the page only formats and positions these values; it never calculates them.
import examples from './aboutExamples.json'

export interface ExampleCandidate {
  text: string
  logProbability: number
  probability: number
}

export interface ExampleStep {
  text: string
  logProbability: number
  probability: number
  otherProbability: number
  candidates: ExampleCandidate[]
}

/** A token of the question: its text and ID are real (Qwen3 tokenizer); the numbers are made up. */
export interface PathToken {
  text: string
  id: number
  /** Made-up first numbers of the token's row of the embedding table. */
  embeddingRow: number[]
  /** Made-up first numbers of the token's vector after the last layer. */
  lastLayer: number[]
}

export interface PathCandidate {
  text: string
  /** Made-up score. */
  logit: number
  /** exp(logit − logSumExp), checked by the backend test. */
  probability: number
}

export interface PathAnswerStep {
  /** The token added to the answer; null is the end token, which is never shown as text. */
  text: string | null
  /** Made-up probability of the chosen token. */
  probability: number
}

/**
 * The inference-path figure: an illustrative question turned into an answer. Only the tokens and IDs are real; every
 * vector, logit and probability is made up and labelled as such in the figure.
 */
export interface InferencePathExample {
  question: string
  answer: string
  tokens: PathToken[]
  logSumExp: number
  candidates: PathCandidate[]
  otherProbability: number
  answerSteps: PathAnswerStep[]
}

export interface AboutExample {
  /** The text the run started from (model input, not translated). */
  text: string
  steps: ExampleStep[]
  /** Index of the candidate where the sampling figure's illustrative draw lands. */
  sampledCandidate: number
  path: InferencePathExample
}

export const aboutExamples: Record<'en-US' | 'pt-BR', AboutExample> = {
  'en-US': examples['en-US'],
  'pt-BR': examples['pt-BR'],
}
