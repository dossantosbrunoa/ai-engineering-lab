// The samples are bundled at build time from datasets/, their single source of truth (ADR-005).
// Loading one never calls the API; only "Run" does. The content is the same in both languages.
import csharp from '@datasets/tokenization/csharp.txt?raw'
import english from '@datasets/tokenization/english.txt?raw'
import japanese from '@datasets/tokenization/japanese.txt?raw'
import portuguese from '@datasets/tokenization/portuguese.txt?raw'
import json from '@datasets/tokenization/sample.json?raw'

export const samples = [
  { id: 'portuguese', path: 'datasets/tokenization/portuguese.txt', text: portuguese },
  { id: 'english', path: 'datasets/tokenization/english.txt', text: english },
  { id: 'japanese', path: 'datasets/tokenization/japanese.txt', text: japanese },
  { id: 'json', path: 'datasets/tokenization/sample.json', text: json },
  { id: 'csharp', path: 'datasets/tokenization/csharp.txt', text: csharp },
] as const

export type Sample = (typeof samples)[number]

/** The sample shown on the first visit: Portuguese for a Portuguese interface, English otherwise. */
export function initialSample(language: string | undefined): Sample {
  return samples.find((sample) => sample.id === (language?.startsWith('pt') ? 'portuguese' : 'english'))!
}
