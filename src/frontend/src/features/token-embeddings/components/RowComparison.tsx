import { useTranslation } from 'react-i18next'
import { TooltipProvider } from '@/components/ui/tooltip'
import { useLocaleFormat } from '../format'
import type { CompareRowsResponse } from '../types'
import { MetricInfo } from './MetricInfo'
import { TokenText } from './TokenText'

/** The table rows of the two selected tokens: IDs, positions, the first numbers, the cosine and exact identity. */
export function RowComparison({ result }: { result: CompareRowsResponse }) {
  const { t } = useTranslation('tokenEmbeddings')
  const format = useLocaleFormat()
  const rows = [
    { key: 'a', label: t('input.sentenceA'), token: result.tokenA, preview: result.previewA, tail: result.tailA },
    { key: 'b', label: t('input.sentenceB'), token: result.tokenB, preview: result.previewB, tail: result.tailB },
  ] as const

  return (
    <TooltipProvider delayDuration={150}>
      <section className="space-y-3" data-testid="row-comparison" aria-labelledby="row-comparison-heading">
        <h3 id="row-comparison-heading" className="font-medium">
          {t('compare.heading')}
        </h3>
        <ul className="space-y-2">
          {rows.map((row) => (
            <li key={row.key} className="space-y-1" data-row={row.key}>
              <p>
                {row.label}:{' '}
                <code className="rounded-sm bg-slate-100 px-1 font-mono text-slate-900">
                  <TokenText value={row.token.value} />
                </code>{' '}
                · {t('tokens.tooltip', { id: String(row.token.id), position: format.integer(row.token.position) })}
              </p>
              <p className="text-muted-foreground">
                {t('compare.preview', {
                  first: format.integer(row.preview.length),
                  last: format.integer(row.tail.length),
                  count: format.integer(result.model.dimension),
                })}
                :{' '}
                <span className="font-mono tabular-nums break-words" data-testid={`row-numbers-${row.key}`}>
                  {[...row.preview.map(format.fourDecimals), '…', ...row.tail.map(format.fourDecimals)].join('; ')}
                </span>
              </p>
            </li>
          ))}
        </ul>
        <div className="flex flex-wrap items-end gap-x-8 gap-y-2">
          <div>
            <p className="inline-flex items-center gap-1.5">
              {t('compare.cosine')}
              <MetricInfo label={t('compare.cosine')}>{result.zeroVector ? t('tooltip.zeroVector') : t('tooltip.cosine')}</MetricInfo>
            </p>
            <p className="text-3xl font-semibold tabular-nums" data-testid="row-cosine">
              {result.cosine === null ? '—' : format.fourDecimals(result.cosine)}
            </p>
          </div>
          <p className="inline-flex items-center gap-1.5 font-medium" data-testid="row-identical">
            {result.exactlyIdentical ? t('compare.identical') : t('compare.notIdentical')}
            <MetricInfo label={t('compare.maxDiff')}>{t('tooltip.maxDiff', { value: format.difference(result.maxAbsDifference) })}</MetricInfo>
          </p>
        </div>
      </section>
    </TooltipProvider>
  )
}
