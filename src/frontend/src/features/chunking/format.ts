import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import type { MetricKind } from './summaryMetrics'
import type { ApiError, ApiErrorCode, ChunkingRequest, Strategy } from './types'

// Stable API codes stay unchanged in data; translation keys are camelCase because
// i18next reserves "_" for plural and context suffixes.
export const errorTranslationKeys = {
  INVALID_REQUEST: 'errors.invalidRequest',
  TEXT_REQUIRED: 'errors.textRequired',
  TEXT_TOO_LONG: 'errors.textTooLong',
  STRATEGY_REQUIRED: 'errors.strategyRequired',
  STRATEGY_UNSUPPORTED: 'errors.strategyUnsupported',
  CHUNK_SIZE_REQUIRED: 'errors.chunkSizeRequired',
  CHUNK_SIZE_OUT_OF_RANGE: 'errors.chunkSizeOutOfRange',
  OVERLAP_OUT_OF_RANGE: 'errors.overlapOutOfRange',
  TOO_MANY_CHUNKS: 'errors.tooManyChunks',
  NOT_A_WHOLE_NUMBER: 'errors.notAWholeNumber',
  NETWORK_ERROR: 'errors.networkError',
  UNKNOWN_ERROR: 'errors.unknownError',
} as const satisfies Record<ApiErrorCode, `errors.${string}`>

/** Number formatters for the current language. Raw data (offsets, text, JSON) is never formatted. */
export function useLocaleFormat() {
  const { i18n } = useTranslation()
  const locale = i18n.resolvedLanguage ?? i18n.language

  return useMemo(() => {
    const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
    const decimal = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
    const percent = new Intl.NumberFormat(locale, { style: 'percent', minimumFractionDigits: 1, maximumFractionDigits: 1 })
    // Differences always show their sign ("+3", "−20"); zero is shown without a sign.
    const signedInteger = new Intl.NumberFormat(locale, { maximumFractionDigits: 0, signDisplay: 'exceptZero' })
    const signedDecimal = new Intl.NumberFormat(locale, {
      minimumFractionDigits: 1,
      maximumFractionDigits: 1,
      signDisplay: 'exceptZero',
    })

    return {
      integer: (value: number) => integer.format(value),
      decimal: (value: number) => decimal.format(value),
      percent: (value: number) => percent.format(value),
      signedInteger: (value: number) => signedInteger.format(value),
      signedDecimal: (value: number) => signedDecimal.format(value),
    }
  }, [locale])
}

/** Formats a summary metric value for the current language. */
export function useMetricFormat() {
  const format = useLocaleFormat()
  return (kind: MetricKind, value: number) => format[kind](value)
}

/**
 * Localized message for a stable error code; numeric parameters are formatted for the current language.
 * `strategy` is the strategy of the request that failed. TOO_MANY_CHUNKS needs it: for fixed size the
 * count is an estimate and the advice is about chunk size and overlap; for paragraphs and sentences the
 * count is exact and those settings do not exist.
 */
export function useErrorMessage(strategy?: Strategy) {
  const { t } = useTranslation('chunking')
  const format = useLocaleFormat()

  return (error: ApiError) => {
    const key =
      error.code === 'TOO_MANY_CHUNKS' && strategy !== undefined && strategy !== 'fixed'
        ? 'errors.tooManyChunksStructural'
        : errorTranslationKeys[error.code]
    const parameters: Record<string, string> = { status: '—' }
    for (const [key, value] of Object.entries(error.parameters ?? {})) {
      if (typeof value === 'number') parameters[key] = format.integer(value)
      else if (Array.isArray(value)) parameters[key] = value.map(String).join(', ')
      else parameters[key] = String(value)
    }
    // i18next's types cannot check a union of keys together with interpolation options.
    // The keys are checked by `satisfies` above, by the translation parity tests and by the
    // error message tests in ChunkingLabPage.test.tsx.
    const translate = t as unknown as (key: string, options: Record<string, string>) => string
    return translate(key, parameters)
  }
}

/**
 * Description of a run's configuration: the strategy name (same label as the Configuration radio)
 * plus chunk size and overlap when they apply, e.g. "Fixed size (chunk size 80, overlap 20)".
 */
export function useRunLabel() {
  const { t } = useTranslation('chunking')

  return (request: ChunkingRequest) => {
    const strategy = t(`config.strategy.options.${request.strategy}.label`)
    return request.strategy === 'fixed'
      ? t('results.runLabel.fixed', {
          strategy,
          chunkSize: String(request.chunkSize ?? '—'),
          overlap: String(request.overlap ?? 0),
        })
      : strategy
  }
}
