import { Fragment, memo, useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { useIntegerFormat } from '../format'
import { describeTokens, glyphsOf, isWhitespace, type Glyph } from '../tokenView'
import type { Token } from '../types'

type Marker = Exclude<Glyph['kind'], 'text'>

const markers: Record<Marker, string> = {
  space: '·',
  newline: '↵',
  carriageReturn: '␍',
  tab: '→',
}

/** The token value with visible markers for spaces, tabs and line breaks. Presentation only. */
function Visible({ value }: { value: string }) {
  return (
    <>
      {glyphsOf(value).map((glyph, i) =>
        glyph.kind === 'text' ? (
          <Fragment key={i}>{glyph.text}</Fragment>
        ) : (
          // slate-600 keeps at least 4.5:1 on every background used here (box, highlight, tooltip code).
          <span key={i} className="text-slate-600">
            {markers[glyph.kind]}
          </span>
        ),
      )}
    </>
  )
}

const isInTooltip = (element: Element) => element.closest('[data-token-tooltip]') !== null

const nextPosition: Record<string, (position: number, last: number) => number> = {
  ArrowRight: (position, last) => Math.min(position + 1, last),
  ArrowDown: (position, last) => Math.min(position + 1, last),
  ArrowLeft: (position) => Math.max(position - 1, 0),
  ArrowUp: (position) => Math.max(position - 1, 0),
  Home: () => 0,
  End: (_position, last) => last,
}

// At rest every box looks the same. The highlight uses color plus an outline and an underline; the other
// boxes fade by switching to gray text (about 4.5:1 on the box background, WCAG AA) instead of opacity.
// Each state sets its own background: the classes are joined without tailwind-merge, so a background in
// `base` would override the highlight background in the generated CSS.
const boxClasses = {
  base: 'max-w-full cursor-default rounded-md border px-1 py-0.5 break-all whitespace-pre-wrap focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
  rest: 'border-slate-300 bg-slate-50 text-slate-900',
  highlighted: 'border-indigo-600 bg-indigo-100 text-slate-900 underline decoration-2 underline-offset-4 outline-2 outline-offset-1 outline-indigo-700',
  dimmed: 'border-slate-200 bg-slate-50 text-slate-500',
}

interface TokenBoxProps {
  token: Token
  position: number
  total: string
  occurrences: number
  isTabStop: boolean
  highlighted: boolean
  dimmed: boolean
  open: boolean
  onSelectToken: (position: number) => void
  onOpenChange: (position: number, open: boolean) => void
  onKeyDownToken: (event: KeyboardEvent<HTMLLIElement>, position: number) => void
  registerBox: (position: number, element: HTMLLIElement | null) => void
  /** Esc while the tooltip is open (the tooltip can hold the focus so the learner can select and copy the ID). */
  onTooltipEscape: (position: number) => void
}

/**
 * One token box with its tooltip. Memoized: moving between tokens only re-renders the boxes whose
 * highlight state changes, which matters with thousands of tokens.
 */
const TokenBox = memo(function TokenBox(props: TokenBoxProps) {
  const { token, position, total, occurrences, isTabStop, highlighted, dimmed, open } = props
  const { t } = useTranslation('tokenization')
  const integer = useIntegerFormat()
  const label = t('results.token.label', { position: integer(position + 1), total })

  // What a screen reader says for the value: whitespace is named ("space, “program”"), because a
  // leading space inside quotes is usually not announced.
  function spokenValue(): string {
    if (token.value === null) return t('results.token.partial')
    const parts = glyphsOf(token.value).map((glyph) => (glyph.kind === 'text' ? `“${glyph.text}”` : t(`results.token.glyphs.${glyph.kind}`)))
    const spoken = parts.join(', ')
    return isWhitespace(token.value) ? `${t('results.token.whitespace')}: ${spoken}` : spoken
  }

  function shownValue(): ReactNode {
    if (token.value === null) return t('results.token.partial')
    return (
      <>
        {isWhitespace(token.value) ? <span className="me-2">{t('results.token.whitespace')}:</span> : null}
        <code className="rounded-sm bg-slate-100 px-1 font-mono whitespace-pre text-slate-900">
          <Visible value={token.value} />
        </code>
      </>
    )
  }

  // The box itself names the token and its value; the tooltip adds only what the name lacks, so a screen
  // reader does not hear the same data twice (Radix announces `aria-label` instead of the visible content).
  const details = t('results.token.description', { id: String(token.id), occurrences: integer(occurrences) })

  return (
    // The tooltip is controlled by the list instead of by Radix alone: Radix ignores touch and does not open
    // on a focus that comes from a click, so the token data could not be read on a phone.
    <Tooltip open={open} onOpenChange={(next) => props.onOpenChange(position, next)}>
      <TooltipTrigger asChild>
        <li
          ref={(element) => props.registerBox(position, element)}
          tabIndex={isTabStop ? 0 : -1}
          onFocus={() => props.onSelectToken(position)}
          // A click or tap focuses and selects the box, also when it already had the focus (after Esc).
          onClick={(event) => {
            event.currentTarget.focus()
            props.onSelectToken(position)
          }}
          onKeyDown={(event) => props.onKeyDownToken(event, position)}
          data-token-index={token.index}
          data-token-id={token.id}
          data-highlighted={highlighted ? 'true' : undefined}
          data-dimmed={dimmed ? 'true' : undefined}
          className={[
            boxClasses.base,
            token.value === null ? 'border-dashed' : '',
            highlighted ? boxClasses.highlighted : dimmed ? boxClasses.dimmed : boxClasses.rest,
          ].join(' ')}
        >
          <span className="sr-only">
            {label}: {spokenValue()}
          </span>
          <span aria-hidden="true">{token.value === null ? '⋯' : <Visible value={token.value} />}</span>
        </li>
      </TooltipTrigger>
      {/* hideWhenDetached: the tooltip hides when its token scrolls out of the results box. */}
      {/* tabIndex -1: a click inside the tooltip moves the focus here instead of to the page, so the selection
          stays and the learner can select and copy the token data. It is not a Tab stop. */}
      <TooltipContent
        side="top"
        className="max-w-xs text-base"
        aria-label={details}
        hideWhenDetached
        data-token-tooltip=""
        tabIndex={-1}
        onEscapeKeyDown={() => props.onTooltipEscape(position)}
      >
        <div className="space-y-1 text-left">
          <p className="font-semibold">{label}</p>
          <dl className="grid grid-cols-[auto_auto] gap-x-3 gap-y-0.5">
            <dt className="opacity-80">{t('results.token.value')}</dt>
            <dd className="font-medium" data-tooltip-value>
              {shownValue()}
            </dd>
            <dt className="opacity-80">{t('results.token.id')}</dt>
            {/* An identifier, not a quantity: never formatted for the language. */}
            <dd className="font-medium tabular-nums">{String(token.id)}</dd>
          </dl>
          <p>{t('results.token.position', { position: integer(position + 1), total })}</p>
          <p>{t('results.token.occurrences', { value: integer(occurrences) })}</p>
        </div>
      </TooltipContent>
    </Tooltip>
  )
})

/**
 * The tokens returned by the API, one box each, in order. All boxes look the same at rest: color has no
 * meaning, so two different IDs can never look alike.
 *
 * One token is "open" at a time: the one Radix opened (pointer hover, or keyboard focus) wins, otherwise the
 * selected one (focused by keyboard, click or tap). Its tooltip is shown, and every box with the same ID (and
 * only those) is highlighted while all other boxes fade. Highlight and tooltip come from the same value, so
 * they always show the same token. Esc, a tap or click outside the results box, or the focus leaving the list
 * clears the selection. Keyboard: the list is a single Tab stop (roving tabindex); the arrow keys, Home and
 * End move between boxes.
 */
export function TokenList({ tokens }: { tokens: Token[] }) {
  const integer = useIntegerFormat()
  const views = useMemo(() => describeTokens(tokens), [tokens])
  const [active, setActive] = useState(0)
  // The selected box: focused by keyboard, click or tap.
  const [selected, setSelected] = useState<number | null>(null)
  // The box whose tooltip Radix opened (pointer hover, or the focus event of the trigger).
  const [radixOpen, setRadixOpen] = useState<number | null>(null)
  const listRef = useRef<HTMLOListElement>(null)
  const boxRefs = useRef<Array<HTMLLIElement | null>>([])
  const last = tokens.length - 1
  // The page remounts this list on every successful run (key), so all state starts fresh for each result.
  const activePosition = Math.min(active, last)
  const openPosition = radixOpen ?? selected
  const highlightedId = openPosition === null ? null : (tokens[openPosition]?.id ?? null)
  const total = integer(tokens.length)

  const clearSelection = useCallback(() => {
    setSelected(null)
    setRadixOpen(null)
  }, [])

  const onSelectToken = useCallback((position: number) => {
    setActive(position)
    setSelected(position)
  }, [])

  // Radix reports open (pointer hover, focus) and close (pointer leave, click, Esc, scroll, outside press).
  const onOpenChange = useCallback((position: number, open: boolean) => {
    setRadixOpen((current) => (open ? position : current === position ? null : current))
  }, [])

  const onKeyDownToken = useCallback(
    (event: KeyboardEvent<HTMLLIElement>, position: number) => {
      if (event.key === 'Escape') {
        clearSelection()
        return
      }
      const next = nextPosition[event.key]?.(position, last)
      if (next === undefined) return
      event.preventDefault() // Arrow keys would otherwise scroll the results box.
      // The keyboard takes over from a resting pointer, so highlight and tooltip follow the new focus.
      setRadixOpen(null)
      setActive(next)
      boxRefs.current[next]?.focus()
    },
    [last, clearSelection],
  )

  const registerBox = useCallback((position: number, element: HTMLLIElement | null) => {
    boxRefs.current[position] = element
  }, [])

  // A tap or click outside the results box (and outside the tooltip) ends the selection. Touch browsers often
  // keep the focus when the learner taps an empty area, so the focus alone cannot be relied on. A click, not a
  // pointerdown: a touch swipe to scroll produces no click. A press that does not move the focus (the results
  // scrollbar, a touch tap) keeps the selection when it is inside the results box. A gesture that starts inside
  // and ends outside also keeps it: the browser sends that click to a common ancestor (often <body>, because
  // the tooltip is in a portal), for example when the learner drags to select the ID and overshoots the tooltip,
  // or presses a token and releases outside. The listeners stay registered for the whole life of the list: a
  // press on a token selects it (focus) during the gesture, and re-registering them then would forget where the
  // press started. Only a primary-button press that the browser does not cancel can become such a click; a
  // right-click or a cancelled touch gesture forgets the press, so a later click without a press (a button
  // activated from the keyboard) is judged by its own target. Clearing an empty selection changes nothing, and
  // the focus is taken from a token only while a token is open: after Esc the token keeps the focus even if the
  // learner then clicks a button that does not take it (Safari), so a new result can still move it to its
  // first token.
  const pressStartedInsideRef = useRef(false)
  const hasOpenTokenRef = useRef(false)
  useEffect(() => {
    hasOpenTokenRef.current = openPosition !== null
  }, [openPosition])
  useEffect(() => {
    const isInside = (target: EventTarget | null) => {
      if (!(target instanceof Element)) return false
      const resultsBox = listRef.current?.closest('[role="region"]') ?? listRef.current
      return resultsBox?.contains(target) === true || isInTooltip(target)
    }
    function onPointerDown(event: PointerEvent) {
      pressStartedInsideRef.current = event.button > 0 ? false : isInside(event.target)
    }
    function onPointerCancel() {
      pressStartedInsideRef.current = false
    }
    function onClick(event: MouseEvent) {
      const startedInside = pressStartedInsideRef.current
      pressStartedInsideRef.current = false
      if (startedInside || isInside(event.target)) return
      const hadOpenToken = hasOpenTokenRef.current
      clearSelection()
      const focused = document.activeElement
      const focusIsInList = focused instanceof HTMLElement && (listRef.current?.contains(focused) || isInTooltip(focused))
      if (hadOpenToken && focusIsInList) focused.blur()
    }
    document.addEventListener('pointerdown', onPointerDown, true)
    document.addEventListener('pointercancel', onPointerCancel, true)
    document.addEventListener('click', onClick, true)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown, true)
      document.removeEventListener('pointercancel', onPointerCancel, true)
      document.removeEventListener('click', onClick, true)
    }
  }, [clearSelection])

  // The focus may move from a token to its tooltip (to select and copy the ID); that keeps the selection. The
  // tooltip is rendered in a portal, but React bubbles its blur event through the component tree to the list's
  // onBlur below, so one handler covers both the tokens and the tooltip.
  const keepsSelection = useCallback(
    (next: Element | null) => next !== null && (listRef.current?.contains(next) === true || isInTooltip(next)),
    [],
  )

  // Esc inside the tooltip: give the focus back to the token before the tooltip closes, so the next Tab
  // continues from the list instead of from the end of the page.
  const onTooltipEscape = useCallback(
    (position: number) => {
      if (document.activeElement instanceof Element && isInTooltip(document.activeElement)) {
        boxRefs.current[position]?.focus()
      }
      clearSelection()
    },
    [clearSelection],
  )

  return (
    <TooltipProvider delayDuration={150}>
      {/* No aria-label: the surrounding region is already named by the Results heading. */}
      <ol
        ref={listRef}
        className="flex flex-wrap gap-1 font-mono"
        onMouseLeave={() => setRadixOpen(null)}
        onBlur={(event) => {
          if (!keepsSelection(event.relatedTarget as Element | null)) clearSelection()
        }}
      >
        {tokens.map((token, position) => {
          const highlighted = highlightedId === token.id
          return (
            <Fragment key={token.index}>
              <TokenBox
                token={token}
                position={position}
                total={total}
                occurrences={views[position]!.occurrences}
                isTabStop={position === activePosition}
                highlighted={highlighted}
                dimmed={highlightedId !== null && !highlighted}
                open={openPosition === position}
                onSelectToken={onSelectToken}
                onOpenChange={onOpenChange}
                onKeyDownToken={onKeyDownToken}
                registerBox={registerBox}
                onTooltipEscape={onTooltipEscape}
              />
              {/* A line break in the text starts a new row of boxes, as in the original text. */}
              {token.value?.endsWith('\n') === true ? <li role="none" aria-hidden="true" className="h-0 basis-full" /> : null}
            </Fragment>
          )
        })}
      </ol>
    </TooltipProvider>
  )
}
