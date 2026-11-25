import { Info } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import type { SummaryMetricKey } from '../summaryMetrics'

/**
 * A metric name with an information button. Its tooltip explains, in plain words, what the metric
 * is and why it matters. It opens on hover and on keyboard focus. Needs a TooltipProvider above it.
 */
export function MetricLabel({ metric }: { metric: SummaryMetricKey }) {
  const { t } = useTranslation('chunking')
  const label = t(`results.summary.items.${metric}.label`)

  return (
    <span className="inline-flex items-center gap-1.5">
      {label}
      <Tooltip>
        <TooltipTrigger asChild>
          <button
            type="button"
            aria-label={t('results.summary.explain', { label })}
            className="rounded-full text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          >
            <Info className="size-4" aria-hidden="true" />
          </button>
        </TooltipTrigger>
        <TooltipContent side="top" className="max-w-xs text-base">
          {t(`results.summary.items.${metric}.help`)}
        </TooltipContent>
      </Tooltip>
    </span>
  )
}
