import { useRef, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { chartMinimum, useLocaleFormat } from '../format'
import type { RunLayersResponse } from '../types'

// Categorical slots 1 and 2 of the validated reference palette (dataviz skill; blue/orange pass the CVD checks on white).
// The orange is below 3:1 against white, so it never carries meaning alone: the line is also dashed, the legend names
// it, and every point has a tooltip with its value.
const sameColor = '#257de0'
const referenceColor = '#f47230'

// Horizontal room left at both ends of the plot, in percent, so the first and last markers are not cut.
const edge = 4

const xPercent = (state: number, count: number) => edge + (state * (100 - 2 * edge)) / (count - 1)

function gridStep(range: number) {
  if (range <= 0.6) return 0.1
  if (range <= 1.2) return 0.2
  return 0.5
}

interface Point {
  state: number
  value: number | null
  label: string
  details: string
  identical: boolean
}

/**
 * The main visualization of LAB-007: for the table row and after each layer, the cosine similarity of the selected
 * token between the two sentences (line 1) and between the selected token and a reference token of sentence A
 * (line 2). Exactly identical states are named in the point's tooltip; the plot is an SVG for the lines and gridlines; markers and
 * every text are HTML, so text keeps the body size and markers keep their size on any screen. Each line is one Tab stop;
 * the arrow keys move between its points, and each point's tooltip opens on focus and hover.
 */
export function LayerChart({ result }: { result: RunLayersResponse }) {
  const { t } = useTranslation('tokenEmbeddings')
  const format = useLocaleFormat()
  const count = result.states.length

  const stateLabel = (state: number) => (state === 0 ? t('layers.axisX.row') : t('layers.axisX.layer', { n: state }))
  const values = result.states.flatMap((state) => [state.cosine, state.referenceCosine]).filter((value): value is number => value !== null)
  const min = chartMinimum(values)
  const y = (value: number) => (1 - (value - min) / (1 - min)) * 100
  const step = gridStep(1 - min)
  const ticks: number[] = []
  for (let tick = 1; tick >= min - 1e-9; tick -= step) ticks.push(Math.round(tick * 10) / 10)

  const cosineText = (value: number | null) => (value === null ? t('layers.undefined') : format.precise(value))

  const same: Point[] = result.states.map((state) => ({
    state: state.state,
    value: state.cosine,
    identical: state.exactlyIdentical,
    label: t('layers.point', { state: stateLabel(state.state), value: cosineText(state.cosine) }),
    details: state.exactlyIdentical
      ? t('layers.pointIdentical')
      : t('layers.pointDifference', { value: format.difference(state.maxAbsDifference) }),
  }))
  const reference: Point[] | null = result.reference
    ? result.states.map((state) => ({
        state: state.state,
        value: state.referenceCosine,
        identical: false,
        label: t('layers.referencePoint', { state: stateLabel(state.state), value: cosineText(state.referenceCosine) }),
        details: t('layers.referenceToken', {
          value: result.reference!.value ?? t('tokens.partial'),
          position: format.integer(result.reference!.position),
        }),
      }))
    : null

  const polyline = (points: Point[]) =>
    points
      .filter((point) => point.value !== null)
      .map((point) => `${xPercent(point.state, count)},${y(point.value!)}`)
      .join(' ')

  return (
    <TooltipProvider delayDuration={100}>
      <div className="space-y-3" data-testid="layer-chart">
        <ul className="flex flex-wrap gap-x-6 gap-y-1" aria-label={t('layers.heading')}>
          <li className="inline-flex items-center gap-2">
            <svg aria-hidden="true" width="28" height="10">
              <line x1="0" y1="5" x2="28" y2="5" stroke={sameColor} strokeWidth="2" strokeLinecap="round" />
            </svg>
            {t('layers.same')}
          </li>
          {result.reference ? (
            <li className="inline-flex items-center gap-2" data-testid="reference-legend">
              <svg aria-hidden="true" width="28" height="10">
                <line x1="0" y1="5" x2="28" y2="5" stroke={referenceColor} strokeWidth="2" strokeDasharray="6 4" />
              </svg>
              {t('layers.reference', {
                value: result.reference.value === null ? t('tokens.partial') : `“${result.reference.value}”`,
                position: format.integer(result.reference.position),
              })}
            </li>
          ) : null}
        </ul>
        {result.reference ? null : (
          <p className="text-muted-foreground" data-testid="no-reference">
            {t('layers.noReference')}
          </p>
        )}

        <p>{t('layers.axisY', { min: format.oneDecimal(min) })}</p>
        {/* overflow-x also clips vertically: the top padding keeps the label "1.0" and markers at 1 whole. */}
        <div className="overflow-x-auto pt-4 pb-1">
          <div role="group" aria-label={t('layers.chartLabel')} className="min-w-[34rem]">
            <div className="flex">
              {/* y tick labels */}
              <div className="relative h-64 w-14 shrink-0" aria-hidden="true">
                {ticks.map((tick) => (
                  <span key={tick} className="absolute right-2 -translate-y-1/2 tabular-nums text-muted-foreground" style={{ top: `${y(tick)}%` }}>
                    {format.oneDecimal(tick)}
                  </span>
                ))}
              </div>
              <div className="relative h-64 flex-1 border-b border-l border-slate-300">
                <svg aria-hidden="true" className="absolute inset-0 size-full overflow-visible" viewBox="0 0 100 100" preserveAspectRatio="none">
                  {ticks.map((tick) => (
                    <line key={tick} x1="0" x2="100" y1={y(tick)} y2={y(tick)} stroke="#e2e8f0" strokeWidth="1" vectorEffect="non-scaling-stroke" />
                  ))}
                  {reference ? (
                    <polyline points={polyline(reference)} fill="none" stroke={referenceColor} strokeWidth="2" strokeDasharray="6 4" vectorEffect="non-scaling-stroke" />
                  ) : null}
                  <polyline points={polyline(same)} fill="none" stroke={sameColor} strokeWidth="2" strokeLinejoin="round" strokeLinecap="round" vectorEffect="non-scaling-stroke" />
                </svg>
                {reference ? <Markers points={reference} count={count} y={y} color={referenceColor} series="reference" /> : null}
                <Markers points={same} count={count} y={y} color={sameColor} series="same" />
              </div>
            </div>
            {/* x labels */}
            <div className="relative ml-14 h-14" aria-hidden="true">
              {result.states.map((state) => (
                <span
                  key={state.state}
                  className="absolute top-1 w-16 -translate-x-1/2 text-center leading-tight"
                  style={{ left: `${xPercent(state.state, count)}%` }}
                >
                  {stateLabel(state.state)}
                </span>
              ))}
            </div>
          </div>
        </div>
      </div>
    </TooltipProvider>
  )
}

const moves: Record<string, (index: number, last: number) => number> = {
  ArrowRight: (i, last) => Math.min(i + 1, last),
  ArrowLeft: (i) => Math.max(i - 1, 0),
  Home: () => 0,
  End: (_i, last) => last,
}

function Markers({
  points,
  count,
  y,
  color,
  series,
}: {
  points: Point[]
  count: number
  y: (value: number) => number
  color: string
  series: 'same' | 'reference'
}) {
  const shown = points.filter((point) => point.value !== null)
  const refs = useRef<(HTMLButtonElement | null)[]>([])

  function onKeyDown(event: KeyboardEvent<HTMLButtonElement>, index: number) {
    const move = moves[event.key]
    if (!move) return
    event.preventDefault()
    refs.current[move(index, shown.length - 1)]?.focus()
  }

  return (
    <>
      {shown.map((point, index) => (
        <Tooltip key={point.state}>
          <TooltipTrigger asChild>
            <button
              ref={(element) => {
                refs.current[index] = element
              }}
              type="button"
              tabIndex={index === 0 ? 0 : -1}
              aria-label={point.details ? `${point.label}, ${point.details}` : point.label}
              onKeyDown={(event) => onKeyDown(event, index)}
              data-series={series}
              data-state={point.state}
              data-identical={point.identical ? 'true' : undefined}
              className="absolute flex size-6 -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              style={{ left: `${xPercent(point.state, count)}%`, top: `${y(point.value!)}%` }}
            >
              <span
                aria-hidden="true"
                className="block size-2.5 rounded-full ring-2 ring-white"
                style={{ backgroundColor: color }}
              />
            </button>
          </TooltipTrigger>
          <TooltipContent side="top" className="max-w-xs text-base">
            {point.label}
            {point.details ? <span className="block">{point.details}</span> : null}
          </TooltipContent>
        </Tooltip>
      ))}
    </>
  )
}
