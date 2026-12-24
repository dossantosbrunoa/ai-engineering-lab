import type { ChunkingMetrics, Strategy } from './types'

/**
 * Which summary metrics the UI shows, and how to read their value from the API response.
 * The backend keeps returning every metric (see ChunkingMetrics.cs); this module only selects what is
 * shown. Formulas are documented in docs/labs/LAB-001-chunking.md ("Metrics").
 */
export type SummaryMetricKey =
  | 'chunkCount'
  | 'textLength'
  | 'totalChunkLength'
  | 'averageChunkLength'
  | 'repeatedLength'
  | 'volumeIncrease'
  | 'midWordCuts'

export type MetricKind = 'integer' | 'decimal' | 'percent'

interface SummaryMetric {
  key: SummaryMetricKey
  kind: MetricKind
  /** Lengths are shown with the unit "characters". */
  isLength: boolean
  /**
   * Only meaningful for the fixed-size strategy: overlap (repeated text, volume increase) only exists
   * there, and paragraph/sentence chunks always end at punctuation or a blank line, so they never
   * end inside a word.
   */
  fixedOnly: boolean
}

export const summaryMetrics: readonly SummaryMetric[] = [
  { key: 'chunkCount', kind: 'integer', isLength: false, fixedOnly: false },
  { key: 'textLength', kind: 'integer', isLength: true, fixedOnly: false },
  { key: 'totalChunkLength', kind: 'integer', isLength: true, fixedOnly: false },
  { key: 'averageChunkLength', kind: 'decimal', isLength: true, fixedOnly: false },
  { key: 'repeatedLength', kind: 'integer', isLength: true, fixedOnly: true },
  { key: 'volumeIncrease', kind: 'percent', isLength: false, fixedOnly: true },
  { key: 'midWordCuts', kind: 'integer', isLength: false, fixedOnly: true },
]

/** True when overlap and mid-word cuts are relevant for the strategy (only fixed size). */
export const hasFixedOnlyData = (strategy: Strategy) => strategy === 'fixed'

/** The metrics shown for one run. */
export const metricsFor = (strategy: Strategy) =>
  summaryMetrics.filter((metric) => !metric.fixedOnly || hasFixedOnlyData(strategy))

/** The metrics shown when comparing two runs: only those relevant for both strategies. */
export const sharedMetrics = (a: Strategy, b: Strategy) =>
  summaryMetrics.filter((metric) => !metric.fixedOnly || (hasFixedOnlyData(a) && hasFixedOnlyData(b)))

/**
 * Volume increase: how much more text the chunks contain than the original document.
 *   (totalChunkLength − textLength) ÷ textLength
 * It differs from the API's redundancyRatio (repeatedLength ÷ coveredLength), which ignores text
 * outside all chunks. For the fixed-size strategy every character is covered, so both values are equal.
 * The validated text is never empty; the guard only protects against division by zero.
 */
export const volumeIncrease = (metrics: ChunkingMetrics) =>
  metrics.textLength === 0 ? 0 : (metrics.totalChunkLength - metrics.textLength) / metrics.textLength

export function metricValue(key: SummaryMetricKey, metrics: ChunkingMetrics): number {
  return key === 'volumeIncrease' ? volumeIncrease(metrics) : metrics[key]
}
