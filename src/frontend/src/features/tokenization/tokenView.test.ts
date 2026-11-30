import { describe, expect, it } from 'vitest'
import { describeTokens, glyphsOf, isWhitespace } from './tokenView'

describe('describeTokens', () => {
  it('counts the occurrences of each ID', () => {
    const views = describeTokens([
      { index: 0, id: 7, value: 'a' },
      { index: 1, id: 9, value: 'b' },
      { index: 2, id: 7, value: 'a' },
    ])

    expect(views).toEqual([{ occurrences: 2 }, { occurrences: 1 }, { occurrences: 2 }])
  })
})

describe('glyphsOf', () => {
  it('marks spaces, tabs and line breaks without changing the text', () => {
    expect(glyphsOf(' program')).toEqual([{ kind: 'space' }, { kind: 'text', text: 'program' }])
    expect(glyphsOf('a\tb\r\n')).toEqual([
      { kind: 'text', text: 'a' },
      { kind: 'tab' },
      { kind: 'text', text: 'b' },
      { kind: 'carriageReturn' },
      { kind: 'newline' },
    ])
  })

  it('keeps characters made of two UTF-16 units together', () => {
    expect(glyphsOf('👋🏽')).toEqual([{ kind: 'text', text: '👋🏽' }])
  })
})

describe('isWhitespace', () => {
  it('is true only for non-empty whitespace', () => {
    expect(isWhitespace('  ')).toBe(true)
    expect(isWhitespace('\r\n')).toBe(true)
    expect(isWhitespace(' a')).toBe(false)
    expect(isWhitespace('')).toBe(false)
  })
})
