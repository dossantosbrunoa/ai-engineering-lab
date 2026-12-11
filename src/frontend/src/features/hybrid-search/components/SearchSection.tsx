import { Info } from 'lucide-react'
import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { useErrorMessage, useLocaleFormat } from '../format'
import { categoryKeys, limits, type ApiError, type ExampleSummary, type ExamplesUnavailableReason } from '../types'

export interface SearchSectionProps {
  text: string
  textErrors: ApiError[]
  onTextChange: (text: string) => void
  examples: ExampleSummary[]
  examplesUnavailable: ExamplesUnavailableReason | null
  /** The example chosen last, or null; the text may have been edited since. */
  exampleId: string | null
  onExampleChange: (example: ExampleSummary) => void
  k: number
  onKChange: (k: number) => void
  busy: string | null
  onSearch: () => void
}

const fieldClass =
  'block w-full rounded-md border border-input bg-background px-3 py-1.5 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none'

/**
 * The search text, the example searches, K and the Search button. It renders two blocks, so the page can put them in
 * the grid it shares with the results (LAB-004's layout): the label of the text field (row 1, beside the tabs) and
 * the rest (row 2, beside the result). There is no method selector: every search runs the three methods.
 */
export function SearchSection(props: SearchSectionProps) {
  const { t } = useTranslation('hybridSearch')
  const { integer } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { text: useId(), examples: useId(), k: useId() }
  const textHelpId = `${ids.text}-help`
  const textErrorId = `${ids.text}-error`
  const hasTextErrors = props.textErrors.length > 0
  const disabled = props.busy !== null
  const chosen = props.examples.find((example) => example.id === props.exampleId) ?? null
  const edited = chosen !== null && chosen.text !== props.text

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

        <div className="space-y-1.5" data-field="examples">
          <label htmlFor={ids.examples} className="block font-medium">
            {t('search.examples')}
          </label>
          {props.examples.length > 0 ? (
            <select
              id={ids.examples}
              value={chosen?.id ?? ''}
              onChange={(event) => {
                const example = props.examples.find((item) => item.id === event.target.value)
                if (example) props.onExampleChange(example)
              }}
              className={fieldClass}
              data-testid="example-select"
            >
              <option value="" disabled>
                {t('search.chooseExample')}
              </option>
              {props.examples.map((example) => (
                // Example texts are raw input: shown in their own language in both UIs, never translated.
                <option key={example.id} value={example.id} lang={example.language}>
                  {t('search.exampleOption', { text: example.text, category: t(`search.categories.${categoryKeys[example.category]}`) })}
                </option>
              ))}
            </select>
          ) : (
            <p id={ids.examples} data-testid="examples-unavailable">
              {t('search.examplesUnavailable', { reason: t(`search.examplesReasons.${props.examplesUnavailable ?? 'invalid'}`) })}
            </p>
          )}
          {edited ? (
            <p className="text-muted-foreground" data-testid="edited-example">
              {t('search.editedExample')}
            </p>
          ) : null}
        </div>

        <div className="space-y-1.5" data-field="k">
          <label htmlFor={ids.k} className="block font-medium">
            {t('labels.k')}
          </label>
          <select id={ids.k} value={props.k} onChange={(event) => props.onKChange(Number(event.target.value))} className={`${fieldClass} max-w-28`}>
            {limits.kValues.map((value) => (
              <option key={value} value={value}>
                {integer(value)}
              </option>
            ))}
          </select>
        </div>

        <Button
          type="button"
          size="sm"
          className="self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50"
          aria-disabled={disabled}
          onClick={() => !disabled && props.onSearch()}
        >
          {props.busy === 'search' ? t('search.running') : t('search.run')}
        </Button>
      </div>
    </>
  )
}
