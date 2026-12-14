import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { ApiError, ApiErrorCode } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because
// i18next reserves "_" for plural and context suffixes.
export const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  TEXT_REQUIRED: 'errors.textRequired',
  TEXT_TOO_LONG: 'errors.textTooLong',
  TOO_MANY_TOKENS: 'errors.tooManyTokens',
  POSITION_OUT_OF_RANGE: 'errors.positionOutOfRange',
  POSITION_ZERO_NOT_ALLOWED: 'errors.positionZeroNotAllowed',
  TOKEN_IDS_DIFFER: 'errors.tokenIdsDiffer',
  MODEL_FILES_MISSING: 'errors.modelFilesMissing',
  MODEL_FILES_INVALID: 'errors.modelFilesInvalid',
  OPERATION_BUSY: 'errors.operationBusy',
  COMPUTATION_TIMEOUT: 'errors.computationTimeout',
  TOKEN_EMBEDDINGS_FAILED: 'errors.failed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

export interface LocaleFormat {
  integer: (value: number) => string
  /** Four decimal places: cosine similarities and the numbers of a table row. Display only. */
  fourDecimals: (value: number) => string
  /** Up to 7 significant digits: the cosine in a tooltip, so a value close to 1 shows how close. */
  precise: (value: number) => string
  /** Three significant digits: the largest difference, which can be very small (for example 0.000123, never 1.23E-4). */
  difference: (value: number) => string
  /** Two decimals: the illustrative attention weights of the About figure. */
  twoDecimals: (value: number) => string
  /** One decimal: the bottom of the chart's range. */
  oneDecimal: (value: number) => string
}

/** Number formatters for the current language. Raw values are never changed; IDs are never formatted. */
export function useLocaleFormat(): LocaleFormat {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const four = new Intl.NumberFormat(locale, { minimumFractionDigits: 4, maximumFractionDigits: 4 })
    const precise = new Intl.NumberFormat(locale, { maximumSignificantDigits: 7 })
    const plain = new Intl.NumberFormat(locale, { maximumSignificantDigits: 3 })
    const one = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
    const two = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    // Rounding can turn a tiny negative number into "-0.0000"; the sign of zero means nothing to a learner.
    const withoutNegativeZero = (text: string) => (/^-0(?:[.,]0+)?$/.test(text) ? text.slice(1) : text)

    return {
      integer: (value) => integer.format(value),
      fourDecimals: (value) => withoutNegativeZero(four.format(value)),
      precise: (value) => precise.format(value),
      // Plain decimals: scientific notation is not something the lab's beginners are expected to read.
      difference: (value) => plain.format(value),
      oneDecimal: (value) => withoutNegativeZero(one.format(value)),
      twoDecimals: (value) => two.format(value),
    }
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('tokenEmbeddings')
  const { integer } = useLocaleFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = { status: '—', reason: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      // IDs are identifiers, not quantities: never formatted.
      parameters[key] = typeof value === 'number' ? (key.startsWith('id') ? String(value) : integer(value)) : String(value)
    }
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options?: Record<string, string>) => string
    const message = translate(errorTranslationKeys[error.code], parameters)
    const field = error.field === 'textA' || error.field === 'positionA' ? translate('input.sentenceA') : error.field === 'textB' || error.field === 'positionB' ? translate('input.sentenceB') : null
    return field ? translate('errors.field', { field, message }) : message
  }
}

/** The bottom of the chart: the lowest value rounded down to 0.1, never below −1, and below 1 so the range is not empty. */
export function chartMinimum(values: readonly number[]): number {
  const lowest = Math.min(1, ...values)
  const rounded = Math.floor(lowest * 10 + 1e-9) / 10
  return Math.max(-1, Math.min(rounded, 0.9))
}
