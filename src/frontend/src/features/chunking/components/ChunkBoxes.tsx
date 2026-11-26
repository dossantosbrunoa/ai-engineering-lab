import { useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { useLocaleFormat } from '../format'
import { hasFixedOnlyData } from '../summaryMetrics'
import type { Chunk, Strategy } from '../types'

// Light backgrounds with dark text keep the contrast readable; the colors only tell neighbors apart.
// The overlap prefix uses the previous chunk's color and is also underlined, so it does not rely on color alone.
const palette = [
  { box: 'border-sky-300 bg-sky-50', repeated: 'bg-sky-200 decoration-sky-700' },
  { box: 'border-emerald-300 bg-emerald-50', repeated: 'bg-emerald-200 decoration-emerald-700' },
  { box: 'border-amber-300 bg-amber-50', repeated: 'bg-amber-200 decoration-amber-700' },
  { box: 'border-violet-300 bg-violet-50', repeated: 'bg-violet-200 decoration-violet-700' },
  { box: 'border-rose-300 bg-rose-50', repeated: 'bg-rose-200 decoration-rose-700' },
] as const

const colorOf = (index: number) => palette[index % palette.length]!

// Chunks are numbered from 1 for people; the raw `index` from the API (from 0) stays unchanged in the data.
const displayNumber = (chunk: Chunk) => String(chunk.index + 1)

function ChunkData({ chunk, strategy }: { chunk: Chunk; strategy: Strategy }) {
  const { t } = useTranslation('chunking')
  const format = useLocaleFormat()
  const unit = t('results.chunks.unit')

  // Offsets are raw positions and are not localized; lengths are formatted for the language.
  const rows: Array<readonly [string, string]> = [
    [t('results.chunks.start'), String(chunk.start)],
    [t('results.chunks.end'), String(chunk.end)],
    [t('results.chunks.length'), `${format.integer(chunk.length)} ${unit}`],
  ]
  // Overlap and cuts inside words only exist for the fixed-size strategy.
  if (hasFixedOnlyData(strategy)) {
    rows.push(
      [t('results.chunks.overlap'), `${format.integer(chunk.overlapWithPrevious)} ${unit}`],
      [t('results.chunks.endsMidWord'), chunk.endsMidWord ? t('results.chunks.yes') : t('results.chunks.no')],
    )
  }

  return (
    <div className="space-y-1 text-left">
      <p className="font-semibold">{t('results.chunks.label', { index: displayNumber(chunk) })}</p>
      <dl className="grid grid-cols-[auto_auto] gap-x-3 gap-y-0.5">
        {rows.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="opacity-80">{label}</dt>
            <dd className="font-medium tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>
      <p className="opacity-80">{t('results.chunks.positionNote')}</p>
    </div>
  )
}

const nextPosition: Record<string, (position: number, last: number) => number> = {
  ArrowRight: (position, last) => Math.min(position + 1, last),
  ArrowDown: (position, last) => Math.min(position + 1, last),
  ArrowLeft: (position) => Math.max(position - 1, 0),
  ArrowUp: (position) => Math.max(position - 1, 0),
  Home: () => 0,
  End: (_position, last) => last,
}

/**
 * The chunks returned by the API, one colored box each, with their data in a tooltip.
 * Keyboard: the list is a single Tab stop (roving tabindex), so a long result does not add
 * thousands of Tab stops before the summary. The arrow keys, Home and End move between boxes,
 * and focusing a box opens its tooltip.
 */
export function ChunkBoxes({ chunks, strategy }: { chunks: Chunk[]; strategy: Strategy }) {
  const { t } = useTranslation('chunking')
  const [active, setActive] = useState(0)
  const boxRefs = useRef<Array<HTMLLIElement | null>>([])
  // The page remounts this list on every successful run (key), so `active` starts at 0 for each result.
  // The clamp is only a safeguard in case the list is ever reused with fewer chunks.
  const activePosition = Math.min(active, chunks.length - 1)

  function moveFocus(event: KeyboardEvent<HTMLLIElement>, position: number) {
    const next = nextPosition[event.key]?.(position, chunks.length - 1)
    if (next === undefined) return
    event.preventDefault() // Arrow keys would otherwise scroll the results box.
    setActive(next)
    boxRefs.current[next]?.focus()
  }

  return (
    <TooltipProvider delayDuration={150}>
      {/* No aria-label: the surrounding region is already named "Chunks returned by the API". */}
      <ol className="flex flex-wrap gap-1.5">
        {chunks.map((chunk, position) => {
          const color = colorOf(position)
          const previousColor = colorOf(position - 1 + palette.length)
          // Offsets are UTF-16 code units, the same unit as String.prototype.slice.
          const repeated = chunk.content.slice(0, chunk.overlapWithPrevious)
          const rest = chunk.content.slice(chunk.overlapWithPrevious)

          return (
            <Tooltip key={chunk.index}>
              <TooltipTrigger asChild>
                <li
                  ref={(element) => {
                    boxRefs.current[position] = element
                  }}
                  tabIndex={position === activePosition ? 0 : -1}
                  onFocus={() => setActive(position)}
                  onKeyDown={(event) => moveFocus(event, position)}
                  data-chunk-index={chunk.index}
                  className={`max-w-full cursor-default rounded-md border px-1.5 py-0.5 font-mono break-words whitespace-pre-wrap text-slate-900 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none ${color.box}`}
                >
                  <span className="sr-only">{t('results.chunks.label', { index: displayNumber(chunk) })}: </span>
                  {repeated ? (
                    <>
                      <span className="sr-only">{t('results.chunks.repeatedFromPrevious')} </span>
                      <mark
                        data-overlap="true"
                        className={`rounded-sm text-slate-900 underline decoration-2 underline-offset-2 ${previousColor.repeated}`}
                      >
                        {repeated}
                      </mark>
                      <span className="sr-only"> {t('results.chunks.restOfChunk')} </span>
                    </>
                  ) : null}
                  {rest}
                </li>
              </TooltipTrigger>
              <TooltipContent side="top" className="max-w-xs text-base">
                <ChunkData chunk={chunk} strategy={strategy} />
              </TooltipContent>
            </Tooltip>
          )
        })}
      </ol>
    </TooltipProvider>
  )
}
