import { describe, expect, it } from 'vitest'
import { hasLoneSurrogate } from './api'

// Same cases as TokenizationValidatorTests.LoneSurrogate_ReturnsInvalidUnicode in the backend.
describe('hasLoneSurrogate', () => {
  it.each([
    ['a lone high surrogate', 'a\uD800b'],
    ['a lone low surrogate', 'a\uDC00'],
    ['half of an emoji', '\uD83D'],
    ['a pair in the wrong order', '\uDC4B\uD83D'],
  ])('finds %s', (_case, text) => {
    expect(hasLoneSurrogate(text)).toBe(true)
  })

  it.each([
    ['an emoji with a skin-tone modifier', 'Hi 👋🏽'],
    ['Japanese text', 'トークン化'],
    ['accented and combining letters', 'café café'],
    ['an empty text', ''],
  ])('accepts %s', (_case, text) => {
    expect(hasLoneSurrogate(text)).toBe(false)
  })
})
