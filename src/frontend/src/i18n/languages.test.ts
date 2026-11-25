import { describe, expect, it } from 'vitest'
import { normalizeLanguage } from './languages'

describe('normalizeLanguage', () => {
  it.each([
    ['pt-BR', 'pt-BR'],
    ['pt', 'pt-BR'],
    ['pt-PT', 'pt-BR'],
    ['PT_br', 'pt-BR'],
    ['en-US', 'en-US'],
    ['en', 'en-US'],
    ['en-GB', 'en-US'],
  ])('maps %s to %s', (input, expected) => {
    expect(normalizeLanguage(input)).toBe(expected)
  })

  it.each(['fr-FR', 'es', 'de-DE', 'ja', '', '   ', 'not a language', null, undefined])(
    'falls back to en-US for unsupported value %j',
    (input) => {
      expect(normalizeLanguage(input)).toBe('en-US')
    },
  )
})
