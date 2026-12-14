// The fixed examples of the two About figures and the sentence pairs the Experiment card offers. A backend test
// (TokenEmbeddingsAboutExamplesTests) tokenizes these sentences with the lab's tokenizer and checks the tokens, the IDs,
// the positions, the dimension and the number of table rows, so the page cannot show something the lab would not
// produce. The page only displays these values.
import type { SupportedLanguage } from '@/i18n/languages'
import examples from './aboutExamples.json'

export const experimentKeys = ['prefix', 'suffix', 'position', 'different'] as const
export type ExperimentKey = (typeof experimentKeys)[number]

/** A sentence pair of the Experiment card, with the position of the token preselected in each sentence. */
export interface ExperimentExample {
  key: ExperimentKey
  sentences: [string, string]
  positions: [number, number]
}

export interface AboutExample {
  sentences: [string, string]
  /** The token's text, with its leading space. */
  token: string
  id: number
  position: number
  /** Every token of each sentence, as the lab's tokenizer produces them (checked by the backend test). */
  tokens: [string[], string[]]
  /**
   * The attention figure: the second sentence followed by more tokens, the earlier tokens the text names, and one
   * illustrative weight per token up to the target (adding up to 1). The lab does not measure attention.
   */
  attention: { tokens: string[]; highlight: number[]; weights: number[] }
  /** The Experiment card's examples; the first is the default pair, the same as the figure. */
  experiments: ExperimentExample[]
}

export const dimension: number = examples.dimension
/**
 * The last ID the tokenizer can produce (the last added token): the figure's table ends there. The table has padding
 * rows after it (up to vocab_size − 1) that no token uses; the figure leaves them out.
 */
export const lastId: number = examples.lastId
export const aboutExamples = examples.examples as Record<SupportedLanguage, AboutExample>

/** The example whose two sentences are exactly these texts, in any language, or null. */
export function findExperiment(a: string, b: string): ExperimentExample | null {
  for (const example of Object.values(aboutExamples)) {
    const found = example.experiments.find((item) => item.sentences[0] === a && item.sentences[1] === b)
    if (found) return found
  }
  return null
}
