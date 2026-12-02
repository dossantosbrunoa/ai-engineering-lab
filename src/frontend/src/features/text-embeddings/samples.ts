// The samples are bundled at build time from datasets/, their single source of truth (ADR-005).
// Loading one never calls the API; only "Compare texts" does.
import englishFile from '@datasets/text-embeddings/english.json?raw'
import portugueseFile from '@datasets/text-embeddings/portuguese.json?raw'
import type { TextEmbeddingsRequest } from './types'

export const sampleIds = [
  'identical',
  'related-word',
  'animal',
  'unrelated',
  'association',
  'functional',
  'antonym',
  'contrast',
  'multilingual',
  'ambiguity',
  'context',
  'paraphrase',
  'hunger',
  'question',
  'negation',
  'order',
  'support',
  'multilingual-sentence',
] as const
export type SampleId = (typeof sampleIds)[number]

export interface Sample extends TextEmbeddingsRequest {
  id: SampleId
}

const isSample = (value: unknown): value is Sample =>
  typeof value === 'object' &&
  value !== null &&
  'id' in value &&
  'textA' in value &&
  'textB' in value &&
  (sampleIds as readonly unknown[]).includes(value.id) &&
  typeof value.textA === 'string' &&
  typeof value.textB === 'string'

/** Reads a sample file: a JSON array with exactly one pair for each sample ID, in the order of sampleIds. */
export function parseSamples(file: string): readonly Sample[] {
  const value: unknown = JSON.parse(file)
  if (!Array.isArray(value) || !value.every(isSample) || value.map((sample) => sample.id).join() !== sampleIds.join()) {
    throw new Error('A sample file must list one pair of texts for each sample ID, in order.')
  }
  return value
}

export const samplePaths = {
  english: 'datasets/text-embeddings/english.json',
  portuguese: 'datasets/text-embeddings/portuguese.json',
} as const

const samplesByLanguage = { english: parseSamples(englishFile), portuguese: parseSamples(portugueseFile) }

/** The samples of the interface language: Portuguese for a Portuguese interface, English otherwise. */
export const samplesFor = (language: string | undefined) =>
  samplesByLanguage[language?.startsWith('pt') ? 'portuguese' : 'english']

/** The sample shown on the first visit: the paraphrase also used in the About text. */
export const initialSampleId: SampleId = 'paraphrase'

/** The ID of the sample of this language whose two texts are exactly these, if any. */
export const findSampleId = (language: string | undefined, request: TextEmbeddingsRequest) =>
  samplesFor(language).find((sample) => sample.textA === request.textA && sample.textB === request.textB)?.id
