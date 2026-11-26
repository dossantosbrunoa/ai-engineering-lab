import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { TooltipProvider } from '@/components/ui/tooltip'
import { useMetricFormat } from '../format'
import { metricsFor, metricValue } from '../summaryMetrics'
import type { ChunkingRun } from '../types'
import { MetricLabel } from './MetricLabel'

/**
 * Compact summary of one run. The four main metrics are always shown; repeated characters,
 * volume increase and cuts inside words only for the strategy where they are relevant (fixed size).
 */
export function SummaryCards({ run }: { run: ChunkingRun }) {
  const { t } = useTranslation('chunking')
  const formatMetric = useMetricFormat()
  const unit = t('results.summary.unit')

  return (
    <TooltipProvider delayDuration={150}>
      <div className="space-y-2">
        <h3 className="font-medium">{t('results.summary.title')}</h3>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-4">
          {metricsFor(run.request.strategy).map(({ key, kind, isLength }) => (
            <li key={key}>
              <Card className="h-full gap-1 px-4 py-3 shadow-none">
                <span className="text-muted-foreground">
                  <MetricLabel metric={key} />
                </span>
                <span className="text-2xl font-semibold tabular-nums" data-metric={key}>
                  {formatMetric(kind, metricValue(key, run.response.metrics))}
                </span>
                {isLength ? <span className="text-muted-foreground">{unit}</span> : null}
              </Card>
            </li>
          ))}
        </ul>
        <p className="text-muted-foreground">{t('results.summary.unitNote')}</p>
      </div>
    </TooltipProvider>
  )
}
