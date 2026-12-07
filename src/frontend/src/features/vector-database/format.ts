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
  K_OUT_OF_RANGE: 'errors.kOutOfRange',
  SEARCH_EFFORT_OUT_OF_RANGE: 'errors.searchEffortOutOfRange',
  PROBES_OUT_OF_RANGE: 'errors.probesOutOfRange',
  INVALID_METHOD: 'errors.invalidMethod',
  INVALID_TARGET_SIZE: 'errors.invalidTargetSize',
  DATABASE_NOT_PREPARED: 'errors.databaseNotPrepared',
  CORPUS_MISSING: 'errors.corpusMissing',
  CORPUS_INVALID: 'errors.corpusInvalid',
  CORPUS_MISMATCH: 'errors.corpusMismatch',
  EMBEDDING_MODEL_CHANGED: 'errors.embeddingModelChanged',
  INDEX_NOT_READY: 'errors.indexNotReady',
  NOT_ENOUGH_RECORDS: 'errors.notEnoughRecords',
  OPERATION_BUSY: 'errors.operationBusy',
  DATABASE_UNAVAILABLE: 'errors.databaseUnavailable',
  DATABASE_TIMEOUT: 'errors.databaseTimeout',
  EMBEDDING_SERVICE_UNAVAILABLE: 'errors.serviceUnavailable',
  EMBEDDING_MODEL_NOT_AVAILABLE: 'errors.modelNotAvailable',
  EMBEDDING_TIMEOUT: 'errors.timeout',
  INVALID_EMBEDDING_RESPONSE: 'errors.invalidResponse',
  EMBEDDING_FAILED: 'errors.embeddingFailed',
  VECTOR_DATABASE_FAILED: 'errors.failed',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

/** Stable values of the CORPUS_INVALID reason (CorpusInvalidReasons in the backend). */
const corpusInvalidReasons = ['manifest', 'checksum', 'line', 'language', 'duplicate', 'count'] as const

/** The translation key of a CORPUS_INVALID reason, or null for a value this version does not know. */
export function corpusReasonKey(reason: string | null | undefined) {
  const known = corpusInvalidReasons.find((value) => value === reason)
  return known ? (`dependencies.corpusReasons.${known}` as const) : null
}

export interface LocaleFormat {
  integer: (value: number) => string
  /** Four decimal places: distances, recall and vector values of real results. Display only. */
  measured: (value: number) => string
  /** Milliseconds with up to two decimal places. */
  milliseconds: (value: number) => string
  /** Bytes shown as kilobytes (1 KB = 1,024 bytes) with up to one decimal place. */
  kilobytes: (bytes: number) => string
}

/** Number formatters for the current language. Raw values are never changed. */
export function useLocaleFormat(): LocaleFormat {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const measured = new Intl.NumberFormat(locale, { minimumFractionDigits: 4, maximumFractionDigits: 4 })
    const milliseconds = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    const kilobytes = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 })
    // Rounding can turn a tiny negative number into "-0.0000"; the sign of zero means nothing to a learner.
    const withoutNegativeZero = (text: string) => (/^-0(?:[.,]0+)?$/.test(text) ? text.slice(1) : text)

    return {
      integer: (value) => integer.format(value),
      measured: (value) => withoutNegativeZero(measured.format(value)),
      milliseconds: (value) => milliseconds.format(value),
      kilobytes: (bytes) => kilobytes.format(bytes / 1024),
    }
  }, [locale])
}

/** Localized message for a stable error code; numeric parameters are formatted for the current language. */
export function useErrorMessage() {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()

  return (error: ApiError) => {
    const parameters: Record<string, string> = {
      status: '—',
      model: '—',
      maxLength: '—',
      actual: '—',
      min: '—',
      max: '—',
      reason: '—',
      method: '—',
      required: '—',
      available: '—',
      storedDigest: '—',
      currentDigest: '—',
    }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      parameters[key] = typeof value === 'number' ? integer(value) : String(value)
    }
    if (error.code === 'INDEX_NOT_READY' && (parameters.method === 'hnsw' || parameters.method === 'ivfflat')) {
      parameters.method = t(`labels.methods.${parameters.method}`)
    }
    const reasonKey = error.code === 'CORPUS_INVALID' ? corpusReasonKey(parameters.reason) : null
    if (reasonKey) parameters.reason = t(reasonKey)
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above and by the translation parity and error tests.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(errorTranslationKeys[error.code], parameters)
  }
}
