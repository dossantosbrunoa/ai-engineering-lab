import { Info } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { limits, type SearchResultItem } from '../types'

export type MetricKey = 'distance' | 'exactRank' | 'recall' | 'searchTime' | 'indexSize' | 'buildTime'

/**
 * A metric name with an information button. Its tooltip explains the metric in plain words and opens on hover and
 * on keyboard focus. With short, the visible name is the short form used in table headers (only distance and the
 * exact position have one); the full name stays as the accessible name. Needs a TooltipProvider above it.
 */
export function MetricLabel({ metric, short = false }: { metric: MetricKey; short?: boolean }) {
  const { t } = useTranslation('vectorDatabase')
  const label = t(`results.metrics.${metric}.label`)
  const visible = short && (metric === 'distance' || metric === 'exactRank') ? t(`results.metrics.${metric}.short`) : label

  return (
    <span className="inline-flex items-center gap-1.5">
      {visible === label ? (
        label
      ) : (
        <>
          <span aria-hidden="true">{visible}</span>
          <span className="sr-only">{label}</span>
        </>
      )}
      <Tooltip>
        <TooltipTrigger asChild>
          <button
            type="button"
            aria-label={t('results.metrics.explain', { label })}
            className="rounded-full text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          >
            <Info className="size-4" aria-hidden="true" />
          </button>
        </TooltipTrigger>
        <TooltipContent side="top" className="max-w-xs text-base">
          {t(`results.metrics.${metric}.help`)}
        </TooltipContent>
      </Tooltip>
    </span>
  )
}

/**
 * The title of a result's Wikipedia article as a link to the article (the attribution by hyperlink; the page states
 * once, above the results, that they are Wikipedia excerpts with normalized whitespace). Pointing at the title or
 * focusing it with the keyboard opens a table with the excerpt, the language and the record ID; the distance and the
 * positions are columns of the results table. Every value comes from the API response, unchanged.
 */
export function ResultLink({ item }: { item: SearchResultItem }) {
  const { t } = useTranslation('vectorDatabase')
  const source = item.source
  const language =
    source === null ? null : source.language === 'en' || source.language === 'pt' ? t(`attribution.languages.${source.language}`) : source.language
  const linkClass =
    'font-medium underline underline-offset-2 hover:text-primary focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none'

  return (
    <Tooltip>
      <TooltipTrigger asChild>
        {source ? (
          <a href={source.sourceUrl} target="_blank" rel="noreferrer" className={`${linkClass} break-words`} data-result-link={source.sourceId}>
            {source.title}
          </a>
        ) : (
          // A record without metadata has no article: the trigger is a focusable label instead of a link.
          <span tabIndex={0} className={`${linkClass} no-underline`} data-result-link="">
            {t('results.details.untitled')}
          </span>
        )}
      </TooltipTrigger>
      <TooltipContent side="top" className="max-w-md text-base text-wrap">
        <table className="text-left" data-testid="result-details">
          <tbody className="align-top">
            <tr>
              <th scope="row" className="pr-3 font-semibold">
                {t('results.details.excerpt')}
              </th>
              <td className="pb-1 break-words">
                {item.textStart}
                {item.textStart.length >= limits.textStartLength ? '…' : null}
              </td>
            </tr>
            {language === null ? null : (
              <tr>
                <th scope="row" className="pr-3 font-semibold">
                  {t('results.details.language')}
                </th>
                <td>{language}</td>
              </tr>
            )}
            <tr>
              <th scope="row" className="pr-3 font-semibold">
                {t('results.details.id')}
              </th>
              <td className="tabular-nums">{item.id}</td>
            </tr>
          </tbody>
        </table>
      </TooltipContent>
    </Tooltip>
  )
}
