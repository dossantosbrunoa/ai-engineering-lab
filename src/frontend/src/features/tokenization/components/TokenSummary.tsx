import { Info } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { useIntegerFormat } from '../format'
import type { TokenizationResponse } from '../types'

const metrics = [
  { key: 'characters', value: (response: TokenizationResponse) => response.metrics.textLength },
  { key: 'tokens', value: (response: TokenizationResponse) => response.metrics.tokenCount },
] as const

/** The two summary metrics of one run, each with an explanation in a tooltip (hover and keyboard focus). */
export function TokenSummary({ response }: { response: TokenizationResponse }) {
  const { t } = useTranslation('tokenization')
  const integer = useIntegerFormat()

  return (
    <TooltipProvider delayDuration={150}>
      <div className="space-y-2">
        <h3 className="font-medium">{t('results.summary.title')}</h3>
        <ul className="grid grid-cols-2 gap-3 sm:max-w-md">
          {metrics.map(({ key, value }) => {
            const label = t(`results.summary.items.${key}.label`)
            return (
              <li key={key}>
                <Card className="h-full gap-1 px-4 py-3 shadow-none">
                  <span className="inline-flex items-center gap-1.5 text-muted-foreground">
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
                        {t(`results.summary.items.${key}.help`)}
                      </TooltipContent>
                    </Tooltip>
                  </span>
                  <span className="text-2xl font-semibold tabular-nums" data-metric={key}>
                    {integer(value(response))}
                  </span>
                </Card>
              </li>
            )
          })}
        </ul>
      </div>
    </TooltipProvider>
  )
}
