import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { ApiError, ApiErrorCode } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because i18next reserves "_" for plural
// and context suffixes.
const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  TEXT_REQUIRED: 'errors.textRequired',
  TEXT_TOO_LONG: 'errors.textTooLong',
  INVALID_TEXT: 'errors.invalidText',
  SELECTION_UNSUPPORTED: 'errors.selectionUnsupported',
  TEMPERATURE_OUT_OF_RANGE: 'errors.temperatureOutOfRange',
  SEED_OUT_OF_RANGE: 'errors.seedOutOfRange',
  MAX_NEW_TOKENS_OUT_OF_RANGE: 'errors.maxNewTokensOutOfRange',
  OPERATION_BUSY: 'errors.operationBusy',
  INFERENCE_SERVICE_UNAVAILABLE: 'errors.serviceUnavailable',
  INFERENCE_MODEL_NOT_AVAILABLE: 'errors.modelNotAvailable',
  INFERENCE_TIMEOUT: 'errors.timeout',
  INVALID_INFERENCE_RESPONSE: 'errors.invalidResponse',
  INFERENCE_FAILED: 'errors.failed',
  LANGUAGE_MODEL_INFERENCE_FAILED: 'errors.labFailed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

export interface LocaleFormat {
  integer: (value: number) => string
  /** A probability (0–1) as a percentage with two decimal places, for example 12.34%. Display only. */
  percent: (value: number) => string
  /** One decimal place: temperatures (0.6) and durations in seconds (2.5). */
  oneDecimal: (value: number) => string
  /** Two decimal places for the fixed top-p (0.95). */
  twoDecimals: (value: number) => string
}

/** Number formatters for the current language. Raw values are never changed. */
export function useLocaleFormat(): LocaleFormat {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const percent = new Intl.NumberFormat(locale, { style: 'percent', minimumFractionDigits: 2, maximumFractionDigits: 2 })
    const oneDecimal = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
    const twoDecimals = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    return {
      integer: (value) => integer.format(value),
      percent: (value) => percent.format(value),
      oneDecimal: (value) => oneDecimal.format(value),
      twoDecimals: (value) => twoDecimals.format(value),
    }
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('languageModelInference')
  const { integer, oneDecimal } = useLocaleFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = { status: '—', model: '—', max: '—', min: '—', actual: '—', seconds: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      parameters[key] =
        typeof value === 'number' ? (Number.isInteger(value) ? integer(value) : oneDecimal(value)) : String(value)
    }
    for (const key of ['min', 'max'] as const) {
      const value = error.parameters?.[key]
      if (typeof value !== 'number') continue
      // Temperature bounds are tenths (0.1 and 1.0); a seed is an identifier, shown as typed (2147483647).
      if (error.code === 'TEMPERATURE_OUT_OF_RANGE') parameters[key] = oneDecimal(value)
      if (error.code === 'SEED_OUT_OF_RANGE') parameters[key] = String(value)
    }
    // i18next's types cannot check a union of keys together with interpolation options. The keys are checked by
    // `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(errorTranslationKeys[error.code], parameters)
  }
}

/** A visible description for a piece that would otherwise be invisible; the raw text itself is never changed. */
export function invisibleMarker(text: string): 'empty' | 'lineBreak' | 'space' | null {
  if (text === '') return 'empty'
  if (/^\s+$/.test(text)) return text.includes('\n') ? 'lineBreak' : 'space'
  return null
}
