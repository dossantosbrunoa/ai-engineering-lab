// The fixed, invented values shown by the figures of the About text. They are not model outputs. A backend
// test (TextEmbeddingsAboutExamplesTests) checks them with the lab's own CosineSimilarity, so the figures
// cannot say something the calculation would not. The page only displays and positions these values.
import examples from './aboutExamples.json'

export type ExampleWord = 'dog' | 'hound' | 'cat' | 'computer'

export interface WordVector {
  id: ExampleWord
  /** [dimension 1, dimension 2] */
  vector: [number, number]
}

export interface AngleExample {
  degrees: number
  a: [number, number]
  b: [number, number]
  /** Shown with two decimal places. */
  similarity: number
}

export const wordVectors = examples.vectors as WordVector[]
export const angleExamples = examples.angles as AngleExample[]
