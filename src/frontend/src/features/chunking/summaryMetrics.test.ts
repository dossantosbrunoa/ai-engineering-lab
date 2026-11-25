import { describe, expect, it } from 'vitest'
import { metricsFor, metricValue, sharedMetrics, volumeIncrease } from './summaryMetrics'
import type { ChunkingMetrics } from './types'

const metrics = (overrides: Partial<ChunkingMetrics>): ChunkingMetrics => ({
  textLength: 0,
  chunkCount: 0,
  totalChunkLength: 0,
  coveredLength: 0,
  uncoveredLength: 0,
  repeatedLength: 0,
  redundancyRatio: 0,
  minChunkLength: 0,
  maxChunkLength: 0,
  averageChunkLength: 0,
  midWordCuts: 0,
  ...overrides,
})

describe('volumeIncrease', () => {
  it('equals the redundancy ratio for fixed size, where every character is covered', () => {
    // Sample text, fixed size 80, overlap 20 (values from the local smoke test of the real API).
    const fixed = metrics({ textLength: 354, totalChunkLength: 454, coveredLength: 354, repeatedLength: 100, redundancyRatio: 100 / 354 })

    expect(volumeIncrease(fixed)).toBeCloseTo(100 / 354, 10)
    expect(volumeIncrease(fixed)).toBeCloseTo(fixed.redundancyRatio, 10)
  })

  it('differs from the redundancy ratio when text falls outside all chunks', () => {
    // Paragraph strategy drops blank lines: 5 characters are in no chunk and nothing is repeated.
    const paragraphs = metrics({ textLength: 354, totalChunkLength: 349, coveredLength: 349, uncoveredLength: 5, repeatedLength: 0, redundancyRatio: 0 })

    expect(paragraphs.redundancyRatio).toBe(0)
    expect(volumeIncrease(paragraphs)).toBeCloseTo(-5 / 354, 10)
  })

  it('does not divide by zero', () => {
    expect(volumeIncrease(metrics({ textLength: 0, totalChunkLength: 0 }))).toBe(0)
  })

  it('is read through metricValue like the other metrics', () => {
    const m = metrics({ textLength: 23, totalChunkLength: 29, chunkCount: 3 })
    expect(metricValue('volumeIncrease', m)).toBeCloseTo(6 / 23, 10)
    expect(metricValue('chunkCount', m)).toBe(3)
  })
})

describe('metric selection per strategy', () => {
  const keys = (list: ReadonlyArray<{ key: string }>) => list.map((metric) => metric.key)
  const main = ['chunkCount', 'textLength', 'totalChunkLength', 'averageChunkLength']
  const fixedOnly = ['repeatedLength', 'volumeIncrease', 'midWordCuts']

  it('shows overlap and mid-word metrics only for fixed size', () => {
    expect(keys(metricsFor('fixed'))).toEqual([...main, ...fixedOnly])
    expect(keys(metricsFor('paragraph'))).toEqual(main)
    expect(keys(metricsFor('sentence'))).toEqual(main)
  })

  it('compares only metrics relevant for both strategies', () => {
    expect(keys(sharedMetrics('fixed', 'fixed'))).toEqual([...main, ...fixedOnly])
    expect(keys(sharedMetrics('fixed', 'paragraph'))).toEqual(main)
    expect(keys(sharedMetrics('sentence', 'fixed'))).toEqual(main)
    expect(keys(sharedMetrics('paragraph', 'sentence'))).toEqual(main)
  })
})
