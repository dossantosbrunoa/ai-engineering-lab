import { memo, useCallback, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { useLocaleFormat, type LocaleFormat } from '../format'
import { isTermButton, useOpenTerm } from '../openTerm'
import type { VectorizationResponse, VectorizationRun } from '../types'

const nextPosition: Record<string, (position: number, last: number) => number> = {
  ArrowDown: (position, last) => Math.min(position + 1, last),
  ArrowUp: (position) => Math.max(position - 1, 0),
  Home: () => 0,
  End: (_position, last) => last,
}

// "=" before a whole number, which three decimals show exactly, and "≈" before any other value, which is rounded.
// The TF-IDF figure uses the same rule for IDF. Its weight calculations always use "=", because they multiply the
// rounded IDF that the figure shows.
const signOf = (value: number) => (Number.isInteger(value) ? '=' : '≈')

/** Every value comes from the response; nothing is calculated here. */
function TermDetails({ response, position }: { response: VectorizationResponse; position: number }) {
  const { t } = useTranslation('vectorization')
  const { integer, weight } = useLocaleFormat()
  const { vocabulary, vectors, termCounts, documentFrequencies, inverseDocumentFrequencies, metrics } = response

  return (
    // Scrolls when it is taller than the space Radix finds next to the term (for example on a phone). The limit
    // is here and not on the tooltip itself, which would cut off its arrow; 1rem covers its padding.
    <div className="max-h-[calc(var(--radix-tooltip-content-available-height)-1rem)] space-y-1 overflow-y-auto text-left">
      <p className="font-semibold [overflow-wrap:anywhere]">{t('results.detail.label', { term: vocabulary[position] })}</p>
      <p>{t('results.detail.position', { position: integer(position + 1), total: integer(vocabulary.length) })}</p>
      {/* The order of the terms decides their positions. */}
      <p>{t('results.table.order')}</p>
      {termCounts !== null && documentFrequencies !== null && inverseDocumentFrequencies !== null ? (
        <>
          <p>
            {t('results.detail.df', {
              df: integer(documentFrequencies[position]!),
              total: integer(metrics.documentCount),
            })}
          </p>
          <p>
            {t('results.detail.idf', {
              df: integer(documentFrequencies[position]!),
              total: integer(metrics.documentCount),
              sign: signOf(inverseDocumentFrequencies[position]!),
              idf: weight(inverseDocumentFrequencies[position]!),
            })}
          </p>
          <ul>
            {termCounts.map((counts, index) => {
              const count = counts[position]!
              const value = vectors[index]![position]!
              const number = integer(index + 1)
              return (
                <li key={index}>
                  {count === 0
                    ? t('results.detail.zeroWeight', { number })
                    : t('results.detail.weight', { number, tf: integer(count), sign: signOf(value), weight: weight(value) })}
                </li>
              )
            })}
          </ul>
        </>
      ) : null}
    </div>
  )
}

interface TermRowProps {
  /** Identifies the term: its run and position. */
  id: string
  response: VectorizationResponse
  /** Created once by the table: number formatters are slow to create, and there can be 180 rows. */
  format: LocaleFormat
  position: number
  isTabStop: boolean
  open: boolean
  onSelect: (id: string, position: number) => void
  onHover: (id: string, open: boolean) => void
  onKeyDown: (event: KeyboardEvent<HTMLButtonElement>, position: number) => void
  registerButton: (position: number, element: HTMLButtonElement | null) => void
}

/**
 * One vocabulary term and its value in every document. Memoized: opening the details of a term renders only
 * the rows that change, with up to 180 terms.
 */
const TermRow = memo(function TermRow(props: TermRowProps) {
  const { id, response, format, position, isTabStop, open, onSelect, onHover, onKeyDown, registerButton } = props
  const formatValue = response.strategy === 'tfidf' ? format.weight : format.integer

  return (
    <tr data-term-position={position}>
      <th scope="row" className="min-w-24 border-b p-2 text-left align-top font-medium">
        <Tooltip open={open} onOpenChange={(next) => onHover(id, next)}>
          <TooltipTrigger asChild>
            {/* The name is only the term, because it is also the header that screen readers repeat for
                every value in the row; the details are its description.
                Long terms wrap. With 60 characters, a term takes at most about four lines, so the height
                limit, which made the button scroll after about six lines when terms could be longer, is only
                a safeguard: a taller button could leave no free space on the screen for its details. The
                limits are on the button because browsers ignore max-width on table cells, and because a
                scrolling element inside the button would be another Tab stop. */}
            <button
              type="button"
              ref={(element) => registerButton(position, element)}
              tabIndex={isTabStop ? 0 : -1}
              data-term-button=""
              onFocus={() => onSelect(id, position)}
              // Safari does not focus a button when it is clicked. This also reopens the details after Esc.
              onClick={(event) => {
                event.currentTarget.focus()
                onSelect(id, position)
              }}
              onKeyDown={(event) => onKeyDown(event, position)}
              className="max-h-40 w-max max-w-40 overflow-y-auto rounded-sm text-left font-mono underline decoration-dotted underline-offset-4 [overflow-wrap:anywhere] sm:max-w-64 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
            >
              {response.vocabulary[position]}
            </button>
          </TooltipTrigger>
          {/* hideWhenDetached: the details hide when their term scrolls out of the table area.
              preventDefault: a press inside the details keeps the focus on the term, so they stay open. */}
          <TooltipContent
            side="top"
            align="start"
            collisionPadding={8}
            className="max-w-[min(24rem,calc(100vw-1rem))] text-base"
            hideWhenDetached
            data-term-tooltip=""
            onMouseDown={(event) => event.preventDefault()}
          >
            <TermDetails response={response} position={position} />
          </TooltipContent>
        </Tooltip>
      </th>
      {response.vectors.map((vector, index) => {
        const value = vector[position]!
        return (
          // Neutral emphasis: weight as well as color, and no suggestion that a higher value is better.
          <td
            key={index}
            className={`border-b p-2 text-right align-top tabular-nums ${value === 0 ? 'text-muted-foreground' : 'font-semibold'}`}
          >
            {formatValue(value)}
          </td>
        )
      })}
    </tr>
  )
})

interface VectorTableProps {
  run: VectorizationRun
  labelledBy: string
  describedBy: string
}

/**
 * The vocabulary and the vectors of one run: one row per term, in the API's order, and one column per
 * document. Keyboard: the terms are a single Tab stop (roving tabindex); Up and Down move between terms,
 * and Home and End go to the first and last one. The page remounts this table on every new result (key),
 * so it always starts on the first term.
 */
export function VectorTable({ run, labelledBy, describedBy }: VectorTableProps) {
  const { t } = useTranslation('vectorization')
  const format = useLocaleFormat()
  const { openId, select, setHovered, clearHovered, clear } = useOpenTerm()
  const [active, setActive] = useState(0)
  const buttonRefs = useRef<Array<HTMLButtonElement | null>>([])
  const { response } = run
  const last = response.vocabulary.length - 1

  const onSelect = useCallback(
    (id: string, position: number) => {
      setActive(position)
      select(id)
    },
    [select],
  )

  const onKeyDown = useCallback(
    (event: KeyboardEvent<HTMLButtonElement>, position: number) => {
      if (event.key === 'Escape') {
        clear()
        return
      }
      const next = nextPosition[event.key]?.(position, last)
      if (next === undefined) return
      event.preventDefault() // These keys would otherwise scroll the table area or the page.
      buttonRefs.current[next]?.focus() // Its onFocus makes it the Tab stop and opens its details.
    },
    [last, clear],
  )

  const registerButton = useCallback((position: number, element: HTMLButtonElement | null) => {
    buttonRefs.current[position] = element
  }, [])

  return (
    // Separate borders: with collapsed borders, the border of the sticky header scrolls away. Browsers ignore
    // borders on <tr> in this mode, so each cell has its own.
    <table
      className="w-full border-separate border-spacing-0"
      aria-labelledby={labelledBy}
      aria-describedby={describedBy}
      // React also treats the details (rendered in a portal) as part of the table, so moving the pointer
      // from a term to its details does not close them.
      onMouseLeave={clearHovered}
      onBlur={(event) => {
        if (!isTermButton(event.relatedTarget)) clear()
      }}
    >
      <thead>
        <tr>
          <th scope="col" className="sticky top-0 z-10 border-b bg-card p-2 text-left">
            {t('results.table.term')}
          </th>
          {response.vectors.map((_, index) => (
            <th key={index} scope="col" className="sticky top-0 z-10 border-b bg-card p-2 text-right whitespace-nowrap">
              {/* Short, so six documents can fit next to the inputs. Screen readers say the full name. */}
              <span aria-hidden="true">{t('results.table.document', { number: format.integer(index + 1) })}</span>
              <span className="sr-only">{t('input.documentLabel', { number: format.integer(index + 1) })}</span>
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {response.vocabulary.map((term, position) => {
          const id = `${run.id}:${position}`
          return (
            <TermRow
              key={term}
              id={id}
              response={response}
              format={format}
              position={position}
              isTabStop={position === active}
              open={openId === id}
              onSelect={onSelect}
              onHover={setHovered}
              onKeyDown={onKeyDown}
              registerButton={registerButton}
            />
          )
        })}
      </tbody>
    </table>
  )
}
