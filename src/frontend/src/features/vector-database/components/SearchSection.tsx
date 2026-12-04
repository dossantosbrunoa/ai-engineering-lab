import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Info } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { useErrorMessage, useLocaleFormat } from '../format'
import { limits, methodChoices, type ApiError, type MethodChoice } from '../types'

export interface SearchForm {
  k: number
  choice: MethodChoice
  efSearch: number
  probes: number
}

export interface SearchSectionProps {
  form: SearchForm
  onFormChange: (form: SearchForm) => void
  text: string
  textErrors: ApiError[]
  onTextChange: (text: string) => void
  ivfflatLists: number | null
  busy: string | null
  onSearch: () => void
}

const fieldClass =
  'block w-full rounded-md border border-input bg-background px-3 py-1.5 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none'

/**
 * The search text, the Search button, K, the method and only the settings that apply to it. It renders two blocks,
 * so the page can put them in the grid it shares with the results: the label of the text field, with its help in a
 * tooltip (row 1, beside the method names), and the rest (row 2, beside the result). The Search button comes right
 * after the text field and the method has a row of its own; the settings that depend on the method come last, so
 * they appear and disappear without moving anything above them.
 */
export function SearchSection(props: SearchSectionProps) {
  const { form, onFormChange, ivfflatLists, busy, onSearch } = props
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { text: useId(), k: useId(), method: useId(), efSearch: useId(), probes: useId() }
  const textHelpId = `${ids.text}-help`
  const textErrorId = `${ids.text}-error`
  const hasTextErrors = props.textErrors.length > 0
  const usesHnsw = form.choice === 'hnsw' || form.choice === 'all'
  const usesIvfflat = form.choice === 'ivfflat' || form.choice === 'all'
  const maxProbes = ivfflatLists ?? limits.maxIvfflatLists
  const checksAll = usesIvfflat && ivfflatLists !== null && (ivfflatLists === 1 || form.probes >= ivfflatLists)
  const disabled = busy !== null

  return (
    <>
      <div className="flex items-end xl:col-start-1 xl:row-start-1" data-search-row="header">
        <span className="inline-flex items-center gap-1.5">
          <label htmlFor={ids.text} className="block font-semibold">
            {t('search.text')}
          </label>
          <Tooltip>
            <TooltipTrigger asChild>
              <button
                type="button"
                aria-label={t('search.textHelpButton')}
                className="rounded-full text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              >
                <Info className="size-4" aria-hidden="true" />
              </button>
            </TooltipTrigger>
            <TooltipContent side="top" className="max-w-xs text-base">
              {t('search.textHelp')}
            </TooltipContent>
          </Tooltip>
        </span>
        {/* The same help, always in the page for screen readers, as the description of the text field. */}
        <span id={textHelpId} className="sr-only">
          {t('search.textHelp')}
        </span>
      </div>
      <div className="flex min-w-0 flex-col gap-4 xl:col-start-1 xl:row-start-2" data-search-row="body">
        <div className="space-y-1.5">
          <textarea
            id={ids.text}
            value={props.text}
            onChange={(event) => props.onTextChange(event.target.value)}
            rows={4}
            aria-invalid={hasTextErrors || undefined}
            aria-describedby={hasTextErrors ? `${textHelpId} ${textErrorId}` : textHelpId}
            className="block h-28 w-full resize-none rounded-md border border-input bg-background px-3 py-2 text-base shadow-xs focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none aria-invalid:border-destructive"
            data-testid="search-text"
          />
          <p className="text-muted-foreground">
            {t('search.length', { length: integer(props.text.length), max: integer(limits.maxTextLength) })}
          </p>
          {hasTextErrors ? (
            <p id={textErrorId} className="text-destructive">
              {props.textErrors.map(errorMessage).join(' ')}
            </p>
          ) : null}
        </div>

        <Button
          type="button"
          size="sm"
          className="self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50"
          aria-disabled={disabled}
          onClick={() => !disabled && onSearch()}
        >
          {busy === 'search' ? t('search.running') : t('search.run')}
        </Button>

        <div className="space-y-1.5" data-field="k">
          <label htmlFor={ids.k} className="block font-medium">
            {t('labels.k')}
          </label>
          <select
            id={ids.k}
            value={form.k}
            onChange={(event) => onFormChange({ ...form, k: Number(event.target.value) })}
            className={`${fieldClass} max-w-28`}
          >
            {limits.kValues.map((k) => (
              <option key={k} value={k}>
                {integer(k)}
              </option>
            ))}
          </select>
        </div>
        <div className="space-y-1.5" data-field="method">
          <label htmlFor={ids.method} className="block font-medium">
            {t('labels.method')}
          </label>
          <select
            id={ids.method}
            value={form.choice}
            onChange={(event) => onFormChange({ ...form, choice: event.target.value as MethodChoice })}
            className={fieldClass}
          >
            {methodChoices.map((choice) => (
              <option key={choice} value={choice}>
                {t(`labels.methods.${choice}`)}
              </option>
            ))}
          </select>
        </div>

        {/* The settings of the chosen method, always in this order: search effort, then lists searched. */}
        {usesHnsw ? (
          <div className="space-y-1.5" data-field="efSearch">
            <label htmlFor={ids.efSearch} className="block font-medium">
              {t('labels.searchEffort')}
            </label>
            <input
              id={ids.efSearch}
              type="number"
              min={form.k}
              max={limits.maxEfSearch}
              step={1}
              value={form.efSearch}
              onChange={(event) => onFormChange({ ...form, efSearch: Number(event.target.value) })}
              className={`${fieldClass} max-w-28`}
            />
          </div>
        ) : null}
        {usesIvfflat ? (
          <div className="space-y-1.5" data-field="probes">
            <label htmlFor={ids.probes} className="block font-medium">
              {t('labels.listsSearched')}
            </label>
            <input
              id={ids.probes}
              type="number"
              min={1}
              max={maxProbes}
              step={1}
              value={form.probes}
              onChange={(event) => onFormChange({ ...form, probes: Number(event.target.value) })}
              aria-describedby={`${ids.probes}-hint`}
              className={`${fieldClass} max-w-28`}
            />
            <p id={`${ids.probes}-hint`} className="text-muted-foreground" data-testid={checksAll ? 'checks-all' : undefined}>
              {checksAll ? t('search.ivfflatChecksAll') : t('search.maxProbes', { max: integer(maxProbes) })}
            </p>
          </div>
        ) : null}
      </div>
    </>
  )
}
