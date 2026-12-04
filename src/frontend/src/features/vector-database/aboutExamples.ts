// The fixed, invented example shown by the figures of the About text. It is not a result of the lab. A backend test
// (VectorDatabaseAboutExamplesTests) checks every value: the exact order, circle and comparisons; the HNSW links, steps
// and comparisons with the search algorithm of the HNSW paper; the IVFFlat lists, centers, ellipses and comparisons;
// and the recalls with the lab's own SearchMetrics.Recall. The page only displays and positions these values; it
// calculates none of them.
import examples from './aboutExamples.json'

export type ExampleWord =
  | 'apple'
  | 'banana'
  | 'orange'
  | 'hamster'
  | 'cat'
  | 'dog'
  | 'wolf'
  | 'fox'
  | 'bicycle'
  | 'car'
  | 'bus'

/** A point of the drawing: [x, y], with y growing upwards. Closer points stand for closer vectors. */
export type Point = [number, number]

export interface Word {
  id: ExampleWord
  position: Point
  /** The IVFFlat list the word belongs to (1 to 4). */
  list: number
  /** The highest HNSW layer the word is in; every word is also in all the layers below. */
  layer: number
}

export interface HnswStep {
  layer: number
  /** The words the search visits in this layer, in order; the first one is where it starts. */
  path: ExampleWord[]
  /** Linked words compared in this layer, for the first time, that the search does not move to. */
  alsoCompared: ExampleWord[]
}

export interface IvfflatCenter {
  list: number
  position: Point
  /** The half-widths of the ellipse drawn around the list: only an outline, the list is set by the closest center. */
  radius: Point
}

export interface IvfflatRun {
  probes: number
  lists: number[]
  found: ExampleWord[]
  missed: ExampleWord[]
  recall: number
  comparisons: number
}

export interface AboutExamples {
  plane: { minX: number; maxX: number; minY: number; maxY: number }
  query: { id: 'puppy'; position: Point }
  k: number
  words: Word[]
  exact: { order: ExampleWord[]; circleRadius: number; comparisons: number }
  hnsw: {
    entryPoint: ExampleWord
    searchEffort: number
    links: Array<{ layer: number; pairs: Array<[ExampleWord, ExampleWord]> }>
    steps: HnswStep[]
    found: ExampleWord[]
    comparisons: number
  }
  ivfflat: { centers: IvfflatCenter[]; runs: IvfflatRun[] }
}

export const aboutExamples = examples as AboutExamples
