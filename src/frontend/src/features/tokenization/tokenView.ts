import type { Token } from './types'

export interface TokenView {
  /** How many tokens of this result have the same ID. */
  occurrences: number
}

/**
 * Presentation data derived from the IDs the API returned: how many times each ID occurs in the result.
 * Nothing here tokenizes or changes the tokens. Boxes have no per-ID color: with a finite palette, two
 * different IDs could share a color and look like the same token (refinement 2026-11-27).
 */
export function describeTokens(tokens: readonly Token[]): TokenView[] {
  const counts = new Map<number, number>()
  for (const token of tokens) counts.set(token.id, (counts.get(token.id) ?? 0) + 1)
  return tokens.map((token) => ({ occurrences: counts.get(token.id)! }))
}

export const isWhitespace = (value: string) => value.length > 0 && value.trim() === ''

export type Glyph = { kind: 'text'; text: string } | { kind: 'space' } | { kind: 'newline' } | { kind: 'carriageReturn' } | { kind: 'tab' }

/**
 * Splits a token value into what the box shows. Spaces, tabs and line breaks get visible markers
 * (·, →, ↵ and ␍) so a leading space stays visible; the value itself is never changed.
 */
export function glyphsOf(value: string): Glyph[] {
  const glyphs: Glyph[] = []
  let text = ''
  const flush = () => {
    if (text) glyphs.push({ kind: 'text', text })
    text = ''
  }

  for (const char of value) {
    const marker = char === ' ' ? 'space' : char === '\n' ? 'newline' : char === '\r' ? 'carriageReturn' : char === '\t' ? 'tab' : null
    if (marker === null) {
      text += char
    } else {
      flush()
      glyphs.push({ kind: marker })
    }
  }
  flush()
  return glyphs
}
