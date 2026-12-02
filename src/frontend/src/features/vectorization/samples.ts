// The samples are bundled at build time from datasets/, their single source of truth (ADR-005).
// Loading one never calls the API; only "Run" does. The content is the same in both languages.
import englishFile from '@datasets/vectorization/english.json?raw'
import portugueseFile from '@datasets/vectorization/portuguese.json?raw'
import { sameDocuments } from './comparison'

const isStringList = (value: unknown): value is string[] =>
  Array.isArray(value) && value.every((item: unknown) => typeof item === 'string')

/** Reads a sample file, which must be a JSON array of strings. */
export function parseSample(file: string): readonly string[] {
  const value: unknown = JSON.parse(file)
  if (!isStringList(value)) throw new Error('A sample file must be a JSON array of strings.')
  return value
}

export const samples = [
  {
    id: 'portuguese',
    path: 'datasets/vectorization/portuguese.json',
    file: portugueseFile,
    documents: parseSample(portugueseFile),
  },
  { id: 'english', path: 'datasets/vectorization/english.json', file: englishFile, documents: parseSample(englishFile) },
] as const

type Sample = (typeof samples)[number]

/** The sample shown on the first visit: Portuguese for a Portuguese interface, English otherwise. */
export function initialSample(language: string | undefined): Sample {
  return samples.find((sample) => sample.id === (language?.startsWith('pt') ? 'portuguese' : 'english'))!
}

/** The sample that is exactly equal to these documents, if any. */
export const findSample = (documents: readonly string[]) =>
  samples.find((sample) => sameDocuments(sample.documents, documents))
