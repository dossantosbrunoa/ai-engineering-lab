import { useRef, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { useLocaleFormat } from '../format'
import type { Token } from '../types'
import { useSpokenToken } from '../spokenToken'
import { TokenText } from './TokenText'

interface TokenPickerProps {
  /** Already translated, for example "Sentence A". */
  sentenceLabel: string
  tokens: Token[]
  selected: number | null
  onSelect: (position: number) => void
  /** Read-only for a moment (while a run tokenizes): the boxes stay visible and focusable, but selection is ignored. */
  disabled?: boolean
}

const keys: Record<string, (position: number, last: number) => number> = {
  ArrowRight: (p, last) => Math.min(p + 1, last),
  ArrowDown: (p, last) => Math.min(p + 1, last),
  ArrowLeft: (p) => Math.max(p - 1, 0),
  ArrowUp: (p) => Math.max(p - 1, 0),
  Home: () => 0,
  End: (_p, last) => last,
}

/**
 * The tokens of one sentence as a radio group: one token can be selected, by pointer or keyboard (arrows move and
 * select, as in any radio group; Enter and Space also select). Each box has a tooltip with its ID and position that
 * opens on hover and on keyboard focus. The selected box differs by border, background and a check mark, not by color
 * alone.
 */
export function TokenPicker({ sentenceLabel, tokens, selected, onSelect, disabled = false }: TokenPickerProps) {
  const { t } = useTranslation('tokenEmbeddings')
  const { integer } = useLocaleFormat()
  const spoken = useSpokenToken()
  const boxes = useRef<(HTMLButtonElement | null)[]>([])
  const tabStop = selected ?? 0

  function onKeyDown(event: KeyboardEvent<HTMLButtonElement>, position: number) {
    const move = keys[event.key]
    if (!move || disabled) return
    event.preventDefault()
    const next = move(position, tokens.length - 1)
    onSelect(next)
    boxes.current[next]?.focus()
  }

  return (
    <TooltipProvider delayDuration={150}>
      <div role="radiogroup" aria-disabled={disabled || undefined} aria-label={t('tokens.listLabel', { sentence: sentenceLabel })} className="flex flex-wrap gap-1.5">
        {tokens.map((token) => {
          const isSelected = token.position === selected
          const details = t('tokens.tooltip', { id: String(token.id), position: integer(token.position) })
          return (
            <Tooltip key={token.position}>
              <TooltipTrigger asChild>
                <button
                  ref={(element) => {
                    boxes.current[token.position] = element
                  }}
                  type="button"
                  role="radio"
                  aria-checked={isSelected}
                  aria-label={`${spoken(token.value)}, ${details}`}
                  tabIndex={token.position === tabStop ? 0 : -1}
                  aria-disabled={disabled || undefined}
                  onClick={() => {
                    if (!disabled) onSelect(token.position)
                  }}
                  onKeyDown={(event) => onKeyDown(event, token.position)}
                  data-position={token.position}
                  data-selected={isSelected ? 'true' : undefined}
                  className={[
                    'max-w-full rounded-md border px-1.5 py-0.5 font-mono break-all whitespace-pre-wrap focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
                    token.value === null ? 'border-dashed' : '',
                    isSelected
                      ? 'border-indigo-700 bg-indigo-100 text-slate-900 underline decoration-2 underline-offset-4 outline-2 outline-offset-1 outline-indigo-700'
                      : 'border-slate-300 bg-slate-50 text-slate-900 hover:bg-slate-100',
                  ].join(' ')}
                >
                  {isSelected ? <span aria-hidden="true">✓ </span> : null}
                  <TokenText value={token.value} />
                </button>
              </TooltipTrigger>
              <TooltipContent side="top" className="max-w-xs text-base">
                {token.value === null ? `${t('tokens.partial')} · ` : null}
                {details}
              </TooltipContent>
            </Tooltip>
          )
        })}
      </div>
    </TooltipProvider>
  )
}
