import type { CSSProperties, ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { aboutExamples, type ExampleWord, type Point } from '../aboutExamples'
import { useLocaleFormat } from '../format'

// The three figures of the About text, one inside each method's bullet. Every value comes from aboutExamples.json,
// which a backend test checks; this file only displays them and turns points into places on the drawing. The words
// are scattered on a 2D plane, as in LAB-003's figures. Every word is real HTML text at the body size. The drawing
// repeats what the numbered text below it says, so it is hidden from screen readers; the text is not. Nothing here
// can receive focus.

const { plane, query, k, words, exact, hnsw, ivfflat } = aboutExamples
const width = plane.maxX - plane.minX
const height = plane.maxY - plane.minY

/** Data units → SVG units (y grows downwards in SVG). */
const svg = ([x, y]: Point) => ({ x: x - plane.minX, y: plane.maxY - y })
/** Data units → place on the drawing, in percent. */
const place = ([x, y]: Point) => ({ left: `${((x - plane.minX) / width) * 100}%`, top: `${((plane.maxY - y) / height) * 100}%` })
const positionOf = (id: ExampleWord) => words.find((word) => word.id === id)!.position

// Where each name sits around its point, so the names do not cover each other. Presentation only.
const right = 'translate(0.45rem, -50%)'
const left = 'translate(calc(-100% - 0.45rem), -50%)'
const labelShift: Record<ExampleWord | 'puppy', string> = {
  apple: right,
  banana: right,
  orange: right,
  hamster: left,
  cat: left,
  dog: 'translate(-50%, 0.4rem)',
  wolf: right,
  fox: right,
  bicycle: left,
  car: right,
  bus: right,
  puppy: right,
}

// Fixed class names, so Tailwind finds them. The search text is chart-3; the search and its results are chart-1.
const listColors = ['text-chart-2', 'text-chart-4', 'text-chart-5', 'text-chart-1'] as const

const allWords = words.map((word) => word.id)

function useWordNames() {
  const { t, i18n } = useTranslation('vectorDatabase')
  const list = new Intl.ListFormat(i18n.resolvedLanguage ?? i18n.language, { type: 'conjunction' })
  const name = (id: ExampleWord | 'puppy') => t(`figures.words.${id}`)
  return {
    name,
    and: (ids: readonly ExampleWord[]) => list.format(ids.map(name)),
    path: (ids: readonly ExampleWord[]) => ids.map(name).join(' → '),
  }
}

function Figure({ name, caption, children, steps }: { name: string; caption: string; children: ReactNode; steps: string[] }) {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  return (
    <figure className="mt-3 space-y-4 rounded-md border p-4" data-figure={name}>
      <div aria-hidden="true" data-drawing="">
        {children}
      </div>
      <ol className="list-decimal space-y-1.5 pl-6" data-figure-steps="">
        {steps.map((step) => (
          <li key={step}>{step}</li>
        ))}
      </ol>
      <figcaption>
        <strong>{t('figures.fixedExample')}</strong> {caption}{' '}
        {t('figures.simplification', { query: t('figures.words.puppy'), k: integer(k) })}
      </figcaption>
    </figure>
  )
}

/**
 * One drawing of the plane: the SVG marks (lines, points, ellipses) and, over them, the names as HTML text. `labels`
 * lists the words that get a name; the search text always has one.
 */
function Plane({ title, labels, children, name }: { title?: string; labels: readonly ExampleWord[]; children: ReactNode; name: string }) {
  const { name: wordName } = useWordNames()
  const labelled = words.filter((word) => labels.includes(word.id))
  return (
    <div className="mx-auto w-full max-w-[30rem] space-y-1" data-plane={name}>
      {title ? (
        <p className="font-medium" data-plane-title={name}>
          {title}
        </p>
      ) : null}
      <div className="relative w-full" style={{ aspectRatio: `${width} / ${height}` }}>
        <svg focusable="false" className="absolute inset-0 size-full overflow-visible" viewBox={`0 0 ${width} ${height}`}>
          <rect x={0} y={0} width={width} height={height} rx={2} className="fill-muted/40" />
          {children}
          <Dot at={query.position} className="text-chart-3" size={1.7} />
        </svg>
        {labelled.map((word) => (
          <Label key={word.id} at={word.position} shift={labelShift[word.id]} data-label={word.id}>
            {wordName(word.id)}
          </Label>
        ))}
        <Label at={query.position} shift={labelShift.puppy} className="font-bold text-chart-3" data-label="puppy">
          {wordName('puppy')}
        </Label>
      </div>
    </div>
  )
}

function Label({
  at,
  shift,
  children,
  className = '',
  ...data
}: { at: Point; shift: string; children: ReactNode; className?: string } & Record<`data-${string}`, string>) {
  const style: CSSProperties = { ...place(at), transform: shift }
  return (
    <span className={`absolute leading-tight whitespace-nowrap ${className}`} style={style} {...data}>
      {children}
    </span>
  )
}

function Dot({ at, className, size = 1.3, ...data }: { at: Point; className: string; size?: number } & Record<`data-${string}`, string>) {
  const { x, y } = svg(at)
  return <circle cx={x} cy={y} r={size} className={className} fill="currentColor" {...data} />
}

/** A ring around a point: a neighbor found, or where the HNSW search starts in a layer. */
function Ring({ at, className, ...data }: { at: Point; className: string } & Record<`data-${string}`, string>) {
  const { x, y } = svg(at)
  return (
    <circle cx={x} cy={y} r={2.6} className={className} fill="none" stroke="currentColor" strokeWidth={2} vectorEffect="non-scaling-stroke" {...data} />
  )
}

function Line({ from, to, className, dashed = false }: { from: Point; to: Point; className: string; dashed?: boolean }) {
  const a = svg(from)
  const b = svg(to)
  return (
    <line
      x1={a.x}
      y1={a.y}
      x2={b.x}
      y2={b.y}
      className={className}
      stroke="currentColor"
      strokeWidth={1.5}
      strokeDasharray={dashed ? '4 3' : undefined}
      vectorEffect="non-scaling-stroke"
    />
  )
}

/** A step of the search: a thick arrow that stops just before the point it reaches. */
function Arrow({ from, to, ...data }: { from: Point; to: Point } & Record<`data-${string}`, string>) {
  const a = svg(from)
  const b = svg(to)
  const length = Math.hypot(b.x - a.x, b.y - a.y)
  const ux = (b.x - a.x) / length
  const uy = (b.y - a.y) / length
  const tip = { x: b.x - ux * 2.4, y: b.y - uy * 2.4 }
  const base = { x: tip.x - ux * 3, y: tip.y - uy * 3 }
  const head = [`${tip.x},${tip.y}`, `${base.x - uy * 1.6},${base.y + ux * 1.6}`, `${base.x + uy * 1.6},${base.y - ux * 1.6}`].join(' ')
  return (
    <g className="text-chart-1" {...data}>
      <line x1={a.x} y1={a.y} x2={base.x} y2={base.y} stroke="currentColor" strokeWidth={3} vectorEffect="non-scaling-stroke" />
      <polygon points={head} fill="currentColor" />
    </g>
  )
}

// ---- Exact search ----

export function ExactSearchFigure() {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const { name, and } = useWordNames()
  const found = exact.order.slice(0, k)
  const center = svg(query.position)

  return (
    <Figure
      name="exact"
      caption={t('figures.exact.caption', { k: integer(k) })}
      steps={[
        t('figures.exact.compare', { query: name('puppy'), total: integer(words.length), comparisons: integer(exact.comparisons) }),
        t('figures.exact.keep', { k: integer(k), found: and(found) }),
      ]}
    >
      <Plane name="exact" labels={allWords}>
        {words.map((word) => (
          <Line key={word.id} from={query.position} to={word.position} className="text-muted-foreground/70" />
        ))}
        <circle
          cx={center.x}
          cy={center.y}
          r={exact.circleRadius}
          className="text-chart-1"
          fill="none"
          stroke="currentColor"
          strokeWidth={2}
          strokeDasharray="5 4"
          vectorEffect="non-scaling-stroke"
          data-circle=""
        />
        {words.map((word) => (
          <Dot key={word.id} at={word.position} className={found.includes(word.id) ? 'text-chart-1' : 'text-foreground'} data-point={word.id} />
        ))}
        {found.map((id) => (
          <Ring key={id} at={positionOf(id)} className="text-chart-1" data-found={id} />
        ))}
      </Plane>
    </Figure>
  )
}

// ---- HNSW ----

export function HnswFigure() {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const { name, and, path } = useWordNames()
  const topLayer = hnsw.steps[0]!.layer

  const steps = hnsw.steps.map((step) => {
    const values = { layer: integer(step.layer), start: name(step.path[0]!), path: path(step.path), query: name('puppy') }
    if (step.layer === topLayer) return t('figures.hnsw.stepTop', values)
    if (step.layer > 0) return t('figures.hnsw.stepMiddle', values)
    return t('figures.hnsw.stepBottom', { ...values, effort: integer(hnsw.searchEffort) })
  })
  steps.push(t('figures.hnsw.result', { found: and(hnsw.found), comparisons: integer(hnsw.comparisons), total: integer(words.length) }))

  const title = (layer: number) =>
    t(layer === topLayer ? 'figures.hnsw.layerTop' : layer === 0 ? 'figures.hnsw.layerBottom' : 'figures.hnsw.layerMiddle', {
      layer: integer(layer),
    })

  return (
    <Figure name="hnsw" caption={t('figures.hnsw.caption')} steps={steps}>
      <div className="space-y-4">
        {hnsw.steps.map((step) => {
          // A word is in this layer when its highest layer is this one or above.
          const members = words.filter((word) => word.layer >= step.layer).map((word) => word.id)
          const pairs = hnsw.links.find((links) => links.layer === step.layer)?.pairs ?? []
          return (
            <Plane key={step.layer} name={`layer-${step.layer}`} title={title(step.layer)} labels={members}>
              {pairs.map(([a, b]) => (
                <Line key={`${a}-${b}`} from={positionOf(a)} to={positionOf(b)} className="text-muted-foreground" />
              ))}
              {step.path.slice(1).map((id, i) => (
                <Arrow key={id} from={positionOf(step.path[i]!)} to={positionOf(id)} data-arrow={`${step.path[i]}-${id}`} />
              ))}
              {words.map((word) =>
                members.includes(word.id) ? (
                  <Dot
                    key={word.id}
                    at={word.position}
                    className={step.path.includes(word.id) ? 'text-chart-1' : 'text-foreground'}
                    data-member={word.id}
                  />
                ) : (
                  <Dot key={word.id} at={word.position} className="text-muted-foreground/30" size={1} />
                ),
              )}
              <Ring at={positionOf(step.path[0]!)} className="text-chart-1" data-start={step.path[0]!} />
            </Plane>
          )
        })}
      </div>
    </Figure>
  )
}

// ---- IVFFlat ----

export function IvfflatFigure() {
  const { t, i18n } = useTranslation('vectorDatabase')
  const { integer, measured } = useLocaleFormat()
  const { and } = useWordNames()
  const listNames = (lists: number[]) =>
    new Intl.ListFormat(i18n.resolvedLanguage ?? i18n.language, { type: 'conjunction' }).format(lists.map((list) => integer(list)))

  const steps = [
    t('figures.ivfflat.lists', { total: integer(ivfflat.centers.length) }),
    ...ivfflat.runs.map((run) =>
      t(run.missed.length === 0 ? 'figures.ivfflat.runAll' : 'figures.ivfflat.runMissed', {
        probes: integer(run.probes),
        lists: listNames(run.lists),
        found: and(run.found),
        missed: and(run.missed),
        recall: measured(run.recall),
        comparisons: integer(run.comparisons),
        centers: integer(ivfflat.centers.length),
        query: t('figures.words.puppy'),
      }),
    ),
  ]

  return (
    <Figure name="ivfflat" caption={t('figures.ivfflat.caption', { total: integer(ivfflat.centers.length) })} steps={steps}>
      <div className="@container">
        <div className="grid gap-4 @min-[44rem]:grid-cols-2">
          {ivfflat.runs.map((run) => (
            <Plane
              key={run.probes}
              name={`probes-${run.probes}`}
              title={t('figures.ivfflat.runTitle', { probes: integer(run.probes) })}
              labels={allWords}
            >
              {ivfflat.centers.map((center) => {
                const { x, y } = svg(center.position)
                const checked = run.lists.includes(center.list)
                return (
                  <ellipse
                    key={center.list}
                    cx={x}
                    cy={y}
                    rx={center.radius[0]}
                    ry={center.radius[1]}
                    className={listColors[center.list - 1]}
                    fill="currentColor"
                    fillOpacity={checked ? 0.25 : 0.06}
                    stroke="currentColor"
                    strokeWidth={checked ? 2 : 1.5}
                    strokeDasharray={checked ? undefined : '4 3'}
                    vectorEffect="non-scaling-stroke"
                    data-list={center.list}
                    data-checked-list={String(checked)}
                  />
                )
              })}
              {ivfflat.centers.map((center) => (
                <Line key={`to-${center.list}`} from={query.position} to={center.position} className="text-chart-3" dashed />
              ))}
              {ivfflat.centers.map((center) => {
                const { x, y } = svg(center.position)
                return (
                  <polygon
                    key={`center-${center.list}`}
                    points={`${x},${y - 2} ${x + 2},${y} ${x},${y + 2} ${x - 2},${y}`}
                    className="fill-foreground"
                    data-center={center.list}
                  />
                )
              })}
              {words.map((word) => (
                <Dot
                  key={word.id}
                  at={word.position}
                  className={run.lists.includes(word.list) ? 'text-foreground' : 'text-muted-foreground/50'}
                  data-checked={run.lists.includes(word.list) ? word.id : ''}
                />
              ))}
              {run.found.map((id) => (
                <Ring key={id} at={positionOf(id)} className="text-chart-1" data-found={id} />
              ))}
              {run.missed.map((id) => {
                const { x, y } = svg(positionOf(id))
                return (
                  <g key={id} className="text-destructive" data-missed={id}>
                    <line x1={x - 2.2} y1={y - 2.2} x2={x + 2.2} y2={y + 2.2} stroke="currentColor" strokeWidth={2.5} vectorEffect="non-scaling-stroke" />
                    <line x1={x - 2.2} y1={y + 2.2} x2={x + 2.2} y2={y - 2.2} stroke="currentColor" strokeWidth={2.5} vectorEffect="non-scaling-stroke" />
                  </g>
                )
              })}
            </Plane>
          ))}
        </div>
      </div>
    </Figure>
  )
}
