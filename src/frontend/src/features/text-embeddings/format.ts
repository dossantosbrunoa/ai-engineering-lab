import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { ApiError, ApiErrorCode } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because
// i18next reserves "_" for plural and context suffixes.
const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  TEXT_REQUIRED: 'errors.textRequired',
  TEXT_TOO_LONG: 'errors.textTooLong',
  INVALID_TEXT: 'errors.invalidText',
  EMBEDDING_SERVICE_UNAVAILABLE: 'errors.serviceUnavailable',
  EMBEDDING_MODEL_NOT_AVAILABLE: 'errors.modelNotAvailable',
  EMBEDDING_TIMEOUT: 'errors.timeout',
  INVALID_EMBEDDING_RESPONSE: 'errors.invalidResponse',
  EMBEDDING_FAILED: 'errors.failed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

export interface LocaleFormat {
  integer: (value: number) => string
  /** Four decimal places: the similarity and the vector values of a real result. Display only. */
  measured: (value: number) => string
  /** The fixed values of the figures, with at most two decimal places (0.8, 0.78, -0.5). */
  example: (value: number) => string
  /** Two fixed decimal places: the similarities of the angle figure (0.97, 0.00, -1.00). */
  twoDecimals: (value: number) => string
}

/** Number formatters for the current language. Raw values are never changed. */
export function useLocaleFormat(): LocaleFormat {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const measured = new Intl.NumberFormat(locale, { minimumFractionDigits: 4, maximumFractionDigits: 4 })
    const example = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 })
    const twoDecimals = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    // Rounding can turn a tiny negative number into "-0.0000"; the sign of zero means nothing to a learner.
    const withoutNegativeZero = (text: string) => (/^-0(?:[.,]0+)?$/.test(text) ? text.slice(1) : text)

    return {
      integer: (value) => integer.format(value),
      measured: (value) => withoutNegativeZero(measured.format(value)),
      example: (value) => example.format(value),
      twoDecimals: (value) => withoutNegativeZero(twoDecimals.format(value)),
    }
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('textEmbeddings')
  const { integer } = useLocaleFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = { status: '—', model: '—', maxLength: '—', actual: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      parameters[key] = typeof value === 'number' ? integer(value) : String(value)
    }
    if (error.field === 'textA' || error.field === 'textB') parameters.field = t(`input.${error.field}`)
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(errorTranslationKeys[error.code], parameters)
  }
}
