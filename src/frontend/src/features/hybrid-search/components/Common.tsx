import { Info } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { limits, type AnyResult } from '../types'

/**
 * A label with an information button whose tooltip explains it in plain words; it opens on hover and on keyboard
 * focus. Needs a TooltipProvider above it.
 */
export function InfoLabel({ label, help }: { label: string; help: ReactNode }) {
  const { t } = useTranslation('hybridSearch')
  return (
    <span className="inline-flex items-center gap-1.5">
      {label}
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
          {help}
        </TooltipContent>
      </Tooltip>
    </span>
  )
}

/**
 * The title of a result's Wikipedia article as a link to the revision used (the attribution by hyperlink). Pointing at
 * the title or focusing it with the keyboard opens a table with the excerpt, the language, the subject, the record ID
 * and, for the lexical list, the search words found. Every value comes from the API response, unchanged.
 */
export function ResultLink({ item, matchedWords }: { item: AnyResult; matchedWords?: string[] }) {
  const { t } = useTranslation('hybridSearch')
  const { source } = item
  const language = source.language === 'en' || source.language === 'pt' ? t(`results.languages.${source.language}`) : source.language
  const themeKey = `results.themes.${source.theme}`
  // i18next's types cannot check a key built from data; unknown subjects are shown unchanged.
  const translate = t as unknown as (key: string, options: { defaultValue: string }) => string
  const subject = translate(themeKey, { defaultValue: source.theme })
  const row = (label: string, value: ReactNode) => (
    <tr>
      <th scope="row" className="pr-3 font-semibold">
        {label}
      </th>
      <td className="pb-1 break-words">{value}</td>
    </tr>
  )

  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <a
          href={source.sourceUrl}
          target="_blank"
          rel="noreferrer"
          className="font-medium break-words underline underline-offset-2 hover:text-primary focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          data-result-link={item.sourceId}
        >
          {source.title}
        </a>
      </TooltipTrigger>
      <TooltipContent side="top" className="max-w-md text-base text-wrap">
        <table className="text-left" data-testid="result-details">
          <tbody className="align-top">
            {row(
              t('results.details.excerpt'),
              <>
                {item.textStart}
                {item.textStart.length >= limits.textStartLength ? '…' : null}
              </>,
            )}
            {row(t('results.details.language'), language)}
            {row(t('results.details.subject'), subject)}
            {matchedWords === undefined ? null : row(t('results.details.matched'), matchedWords.join(', '))}
            {row(t('results.details.id'), <span className="break-all">{item.sourceId}</span>)}
          </tbody>
        </table>
      </TooltipContent>
    </Tooltip>
  )
}
