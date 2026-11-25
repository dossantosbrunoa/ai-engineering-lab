import { Info } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { TooltipProvider } from '@/components/ui/tooltip'
import { useLocaleFormat, useMetricFormat, useRunLabel } from '../format'
import { metricValue, sharedMetrics, type MetricKind } from '../summaryMetrics'
import type { ChunkingRun } from '../types'
import { MetricLabel } from './MetricLabel'

/**
 * Previous run vs current run. Only metrics relevant for both strategies are listed.
 * The difference is neutral: it is never colored or labelled as better or worse, so the learner
 * draws their own conclusions.
 */
export function RunComparison({ previous, current }: { previous: ChunkingRun; current: ChunkingRun }) {
  const { t } = useTranslation('chunking')
  const format = useLocaleFormat()
  const formatMetric = useMetricFormat()
  const runLabel = useRunLabel()
  const sameText = previous.request.text === current.request.text

  const formatDifference = (kind: MetricKind, difference: number) =>
    kind === 'integer'
      ? format.signedInteger(difference)
      : kind === 'decimal'
        ? format.signedDecimal(difference)
        : t('results.comparison.percentagePoints', { value: format.signedDecimal(difference * 100) })

  return (
    <TooltipProvider delayDuration={150}>
      <div className="space-y-3">
        <h3 className="font-medium">{t('results.comparison.title')}</h3>

        <dl className="grid gap-1 sm:grid-cols-[auto_1fr] sm:gap-x-3">
          <dt className="text-muted-foreground">{t('results.comparison.previous')}</dt>
          <dd data-run="previous">{runLabel(previous.request)}</dd>
          <dt className="text-muted-foreground">{t('results.comparison.current')}</dt>
          <dd data-run="current">{runLabel(current.request)}</dd>
        </dl>

        {!sameText ? (
          <p role="note" className="flex items-start gap-2 text-muted-foreground">
            <Info className="mt-1 size-4 shrink-0" aria-hidden="true" />
            {t('results.comparison.differentTexts')}
          </p>
        ) : null}

        <div className="overflow-x-auto">
          <table className="w-full">
            <thead>
              <tr className="border-b text-left">
                <th scope="col" className="py-2 pr-4">{t('results.comparison.metric')}</th>
                <th scope="col" className="py-2 pr-4 text-right">{t('results.comparison.previous')}</th>
                <th scope="col" className="py-2 pr-4 text-right">{t('results.comparison.current')}</th>
                <th scope="col" className="py-2 text-right">{t('results.comparison.difference')}</th>
              </tr>
            </thead>
            <tbody>
              {sharedMetrics(previous.request.strategy, current.request.strategy).map(({ key, kind }) => {
                const before = metricValue(key, previous.response.metrics)
                const after = metricValue(key, current.response.metrics)
                return (
                  <tr key={key} className="border-b" data-comparison-metric={key}>
                    <th scope="row" className="py-2 pr-4 text-left font-medium">
                      <MetricLabel metric={key} />
                    </th>
                    <td className="py-2 pr-4 text-right tabular-nums" data-col="previous">
                      {formatMetric(kind, before)}
                    </td>
                    <td className="py-2 pr-4 text-right tabular-nums" data-col="current">
                      {formatMetric(kind, after)}
                    </td>
                    <td className="py-2 text-right tabular-nums" data-col="difference">
                      {formatDifference(kind, after - before)}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
        <p className="text-muted-foreground">{t('results.comparison.differenceNote')}</p>
      </div>
    </TooltipProvider>
  )
}
