import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { ApiError, ApiErrorCode } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because
// i18next reserves "_" for plural and context suffixes.
export const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  TEXT_REQUIRED: 'errors.textRequired',
  TEXT_TOO_LONG: 'errors.textTooLong',
  INVALID_UNICODE: 'errors.invalidUnicode',
  TOKENIZATION_FAILED: 'errors.tokenizationFailed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

/**
 * Integer formatter for the current language, for counts and positions.
 * Token IDs are identifiers, not quantities: they are always shown with String(id), never formatted.
 */
export function useIntegerFormat() {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    return (value: number) => integer.format(value)
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('tokenization')
  const integer = useIntegerFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = { status: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      parameters[key] = typeof value === 'number' ? integer(value) : String(value)
    }
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(errorTranslationKeys[error.code], parameters)
  }
}
