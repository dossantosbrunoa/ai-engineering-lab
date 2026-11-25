export const supportedLanguages = ['en-US', 'pt-BR'] as const

export type SupportedLanguage = (typeof supportedLanguages)[number]

export const fallbackLanguage: SupportedLanguage = 'en-US'

/** localStorage key that stores the language the learner chose explicitly. */
export const languageStorageKey = 'ael.language'

/**
 * Maps a BCP 47 language tag to a supported language, or returns null when unsupported.
 * Portuguese variants (pt, pt-PT, pt-BR...) map to pt-BR; English variants map to en-US.
 */
export function matchSupportedLanguage(tag: string | null | undefined): SupportedLanguage | null {
  const primary = tag?.trim().toLowerCase().split(/[-_]/)[0]

  if (primary === 'pt') return 'pt-BR'
  if (primary === 'en') return 'en-US'
  return null
}

/** Like matchSupportedLanguage, but unsupported languages fall back to en-US. */
export function normalizeLanguage(tag: string | null | undefined): SupportedLanguage {
  return matchSupportedLanguage(tag) ?? fallbackLanguage
}

export function isSupportedLanguage(value: string): value is SupportedLanguage {
  return (supportedLanguages as readonly string[]).includes(value)
}
