import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { ApiError, ApiErrorCode, VectorizationRequest } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because
// i18next reserves "_" for plural and context suffixes.
const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  DOCUMENTS_REQUIRED: 'errors.documentsRequired',
  TOO_MANY_DOCUMENTS: 'errors.tooManyDocuments',
  DOCUMENT_REQUIRED: 'errors.documentRequired',
  DOCUMENT_TOO_LONG: 'errors.documentTooLong',
  INVALID_UNICODE: 'errors.invalidUnicode',
  STRATEGY_REQUIRED: 'errors.strategyRequired',
  STRATEGY_UNSUPPORTED: 'errors.strategyUnsupported',
  NGRAM_SIZE_REQUIRED: 'errors.ngramSizeRequired',
  NGRAM_SIZE_OUT_OF_RANGE: 'errors.ngramSizeOutOfRange',
  VECTORIZATION_FAILED: 'errors.vectorizationFailed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

export interface LocaleFormat {
  integer: (value: number) => string
  /** Three fixed decimals, so a weight does not look like a count, and plain "0" for zero. Display only. */
  weight: (value: number) => string
}

/** Number formatters for the current language. Raw data (texts, terms, API values) is never changed. */
export function useLocaleFormat(): LocaleFormat {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const weight = new Intl.NumberFormat(locale, { minimumFractionDigits: 3, maximumFractionDigits: 3 })

    return {
      integer: (value) => integer.format(value),
      weight: (value) => (value === 0 ? integer.format(0) : weight.format(value)),
    }
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('vectorization')
  const { integer } = useLocaleFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = { status: '—', number: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      // The API counts documents from zero; people count them from one.
      if (key === 'index' && typeof value === 'number') parameters.number = integer(value + 1)
      else if (typeof value === 'number') parameters[key] = integer(value)
      else if (Array.isArray(value)) parameters[key] = value.map(String).join(', ')
      else parameters[key] = String(value)
    }
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(errorTranslationKeys[error.code], parameters)
  }
}

/** A run's strategy, with the same name as in the Configuration, plus the size for N-grams. */
export function useRunLabel() {
  const { t } = useTranslation('vectorization')
  const { integer } = useLocaleFormat()

  return (request: VectorizationRequest) => {
    const strategy = t(`config.strategy.options.${request.strategy}.label`)
    return request.ngramSize === null
      ? strategy
      : t('results.runLabel.ngrams', { strategy, size: integer(request.ngramSize) })
  }
}
