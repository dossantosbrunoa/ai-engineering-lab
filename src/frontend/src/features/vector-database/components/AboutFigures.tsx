import type { CSSProperties, ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { aboutExamples, type ExampleWord, type Point } from '../aboutExamples'
import { figureLabels, labelGap, markRadius, labelTransform, type FigureLabels, type LabelSide, type Mark } from '../figureLabels'
import { useLocaleFormat } from '../format'

// The three figures of the About text, one inside each method's bullet. Every value comes from aboutExamples.json,
// which a backend test checks; this file only displays them and turns points into places on the drawing. The words
// are scattered on a 2D plane, as in LAB-003's figures. Every name is real HTML text at the body size, placed on the
// side of its point given by figureLabels.json, where no line crosses it (a frontend test checks this geometry). The
// drawings repeat what the text below them says, so they are hidden from screen readers; the text is not. Nothing
// here can receive focus.

const { plane, query, k, words, exact, hnsw, ivfflat } = aboutExamples
const width = plane.maxX - plane.minX
const height = plane.maxY - plane.minY

/** Data units → SVG units (y grows downwards in SVG). */
const svg = ([x, y]: Point) => ({ x: x - plane.minX, y: plane.maxY - y })
/** Data units → place on the drawing, in percent. */
const place = ([x, y]: Point) => ({ left: `${((x - plane.minX) / width) * 100}%`, top: `${((plane.maxY - y) / height) * 100}%` })
const positionOf = (id: ExampleWord) => words.find((word) => word.id === id)!.position
const allWords = words.map((word) => word.id)

// Fixed class names, so Tailwind finds them. A list that is not checked is a gray dashed outline; a checked list has
// its own color, and list 3, where the missed neighbor is, is red so it stands out.
const checkedListColors: Record<number, string> = { 1: 'text-chart-2', 2: 'text-chart-1', 3: 'text-destructive', 4: 'text-chart-4' }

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

/**
 * The figure frame: first the caption, with the label that says it is a fixed example, so it is read before the
 * drawing; then the key of the search text and the content. The sentence on how the drawing simplifies the vectors is
 * the same for every figure, so only the first one shows it.
 */
function Figure({ name, caption, explainSimplification = false, children }: { name: string; caption: string; explainSimplification?: boolean; children: ReactNode }) {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  return (
    <figure className="mt-3 space-y-4 rounded-md border p-4" data-figure={name}>
      <figcaption>
        <strong>{t('figures.fixedExample')}</strong>{' '}
        {explainSimplification ? <>{t('figures.simplification', { query: t('figures.words.puppy'), k: integer(k) })} </> : null}
        {caption}
      </figcaption>
      <p className="flex items-center gap-2" data-query-key="">
        <svg aria-hidden="true" focusable="false" viewBox="0 0 10 10" className="size-3 shrink-0 text-chart-3">
          <circle cx="5" cy="5" r="5" fill="currentColor" />
        </svg>
        <span>
          <strong className="text-chart-3">{t('figures.words.puppy')}</strong>: {t('figures.queryKey')}
        </span>
      </p>
      {children}
    </figure>
  )
}

/** A numbered list of steps, below the drawing it describes. */
function Steps({ steps, start = 1 }: { steps: string[]; start?: number }) {
  return (
    <ol start={start} className="list-decimal space-y-1.5 pl-6" data-figure-steps="">
      {steps.map((step) => (
        <li key={step}>{step}</li>
      ))}
    </ol>
  )
}

/**
 * One drawing of the plane: the SVG marks and, over them, the names as HTML text, each on the side of its point
 * that figureLabels.json gives for this drawing. The drawing keeps a minimum width, with a scroll bar on narrower
 * screens, so the names never cover the lines; the search text is named in the key above, not on the drawing.
 */
function Plane({
  title,
  labels,
  sides,
  extraLabels = [],
  rings = [],
  children,
  name,
}: {
  title?: string
  labels: readonly ExampleWord[]
  sides: Record<string, LabelSide>
  extraLabels?: Array<{ id: string; at: Point; text: string; className?: string }>
  /** The words drawn with a ring: their names sit outside the ring. */
  rings?: readonly ExampleWord[]
  children: ReactNode
  name: string
}) {
  const { name: wordName } = useWordNames()
  const labelled = words.filter((word) => labels.includes(word.id))
  return (
    <div className="space-y-1" data-plane={name}>
      {title ? (
        <p className="font-medium" data-plane-title={name}>
          {title}
        </p>
      ) : null}
      <div className="overflow-x-auto" aria-hidden="true" data-drawing="">
        {/* A size container, so a name's distance from its mark can follow the drawing's width (cqw units). */}
        <div className="relative mx-auto w-full max-w-[40rem] min-w-[32rem] [container-type:inline-size]" style={{ aspectRatio: `${width} / ${height}` }}>
          <svg focusable="false" className="absolute inset-0 size-full" viewBox={`0 0 ${width} ${height}`}>
            <rect x={0} y={0} width={width} height={height} rx={2} className="fill-muted/40" />
            {children}
            <Dot at={query.position} className="text-chart-3" size={1.8} />
          </svg>
          {labelled.map((word) => (
            <Label
              key={word.id}
              at={word.position}
              side={sides[word.id]!}
              mark={rings.includes(word.id) ? 'ring' : 'dot'}
              data-label={word.id}
              data-side={sides[word.id]!}
            >
              {wordName(word.id)}
            </Label>
          ))}
          {extraLabels.map((label) => (
            <Label
              key={label.id}
              at={label.at}
              side={sides[label.id]!}
              mark="center"
              className={label.className}
              data-label={label.id}
              data-side={sides[label.id]!}
            >
              {label.text}
            </Label>
          ))}
        </div>
      </div>
    </div>
  )
}

function Label({
  at,
  side,
  mark,
  children,
  className = '',
  ...data
}: { at: Point; side: LabelSide; mark: Mark; children: ReactNode; className?: string } & Record<`data-${string}`, string>) {
  const style: CSSProperties = { ...place(at), transform: labelTransform(side, labelGap(mark, width)) }
  return (
    <span className={`absolute leading-tight whitespace-nowrap ${className}`} style={style} {...data}>
      {children}
    </span>
  )
}

function Dot({ at, className, size = markRadius.dot, ...data }: { at: Point; className: string; size?: number } & Record<`data-${string}`, string>) {
  const { x, y } = svg(at)
  return <circle cx={x} cy={y} r={size} className={className} fill="currentColor" {...data} />
}

/** A ring around a point: a neighbor found, or where the HNSW search starts in a layer. */
function Ring({ at, className, ...data }: { at: Point; className: string } & Record<`data-${string}`, string>) {
  const { x, y } = svg(at)
  return (
    <circle cx={x} cy={y} r={markRadius.ring} className={className} fill="none" stroke="currentColor" strokeWidth={2} vectorEffect="non-scaling-stroke" {...data} />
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

  return (
    <Figure name="exact" caption={t('figures.exact.caption', { k: integer(k) })} explainSimplification>
      <Plane name="exact" labels={allWords} sides={figureLabels.exact} rings={found}>
        {words.map((word) => (
          <Line key={word.id} from={query.position} to={word.position} className="text-muted-foreground/70" />
        ))}
        {words.map((word) => (
          <Dot key={word.id} at={word.position} className={found.includes(word.id) ? 'text-chart-1' : 'text-foreground'} data-point={word.id} />
        ))}
        {found.map((id) => (
          <Ring key={id} at={positionOf(id)} className="text-chart-1" data-found={id} />
        ))}
      </Plane>
      <Steps
        steps={[
          t('figures.exact.compare', { query: name('puppy'), total: integer(words.length), comparisons: integer(exact.comparisons) }),
          t('figures.exact.keep', { k: integer(k), found: and(found) }),
        ]}
      />
    </Figure>
  )
}

// ---- HNSW ----

export function HnswFigure() {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const { name, and, path } = useWordNames()
  const topLayer = hnsw.steps[0]!.layer

  const stepText = (layer: number, stepPath: ExampleWord[], alsoCompared: ExampleWord[]) => {
    const values = { layer: integer(layer), start: name(stepPath[0]!), path: path(stepPath), query: name('puppy') }
    if (layer === topLayer) return t('figures.hnsw.stepTop', values)
    if (layer > 0) return t('figures.hnsw.stepMiddle', values)
    return t('figures.hnsw.stepBottom', { ...values, effort: integer(hnsw.searchEffort), alsoCompared: and(alsoCompared) })
  }
  const title = (layer: number) =>
    t(layer === topLayer ? 'figures.hnsw.layerTop' : layer === 0 ? 'figures.hnsw.layerBottom' : 'figures.hnsw.layerMiddle', {
      layer: integer(layer),
    })

  return (
    <Figure name="hnsw" caption={t('figures.hnsw.caption')}>
      {hnsw.steps.map((step, index) => {
        // A word is in this layer when its highest layer is this one or above.
        const members = words.filter((word) => word.layer >= step.layer).map((word) => word.id)
        const pairs = hnsw.links.find((links) => links.layer === step.layer)?.pairs ?? []
        return (
          <div key={step.layer} className="space-y-2" data-layer-block={step.layer}>
            <Plane
              name={`layer-${step.layer}`}
              title={title(step.layer)}
              labels={members}
              sides={figureLabels[`layer-${step.layer}` as keyof FigureLabels]}
              rings={[step.path[0]!]}
            >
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
            <Steps steps={[stepText(step.layer, step.path, step.alsoCompared)]} start={index + 1} />
          </div>
        )
      })}
      <p data-figure-result="">
        {t('figures.hnsw.result', { found: and(hnsw.found), comparisons: integer(hnsw.comparisons), total: integer(words.length) })}
      </p>
    </Figure>
  )
}

// ---- IVFFlat ----

export function IvfflatFigure() {
  const { t, i18n } = useTranslation('vectorDatabase')
  const { integer, measured } = useLocaleFormat()
  const { name, and } = useWordNames()
  const listNames = (lists: number[]) =>
    new Intl.ListFormat(i18n.resolvedLanguage ?? i18n.language, { type: 'conjunction' }).format(lists.map((list) => integer(list)))
  const listLabels = ivfflat.centers.map((center) => ({
    id: `list-${center.list}`,
    at: center.position,
    text: t('figures.ivfflat.listName', { list: integer(center.list) }),
    className: 'font-semibold',
  }))

  return (
    <Figure name="ivfflat" caption={t('figures.ivfflat.caption', { total: integer(ivfflat.centers.length) })}>
      <p>{t('figures.ivfflat.lists', { total: integer(ivfflat.centers.length) })}</p>
      {ivfflat.runs.map((run) => (
        <div key={run.probes} className="space-y-2" data-run-block={run.probes}>
          <Plane
            name={`probes-${run.probes}`}
            title={t('figures.ivfflat.runTitle', { probes: integer(run.probes) })}
            labels={allWords}
            sides={figureLabels.ivfflat}
            extraLabels={listLabels}
            rings={run.found}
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
                  className={checked ? checkedListColors[center.list] : 'text-muted-foreground'}
                  fill="currentColor"
                  fillOpacity={checked ? 0.2 : 0}
                  stroke="currentColor"
                  strokeWidth={checked ? 2.5 : 1.5}
                  strokeDasharray={checked ? undefined : '4 3'}
                  vectorEffect="non-scaling-stroke"
                  data-list={center.list}
                  data-checked-list={String(checked)}
                  data-color={checked ? checkedListColors[center.list] : 'gray'}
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
                  points={`${x},${y - markRadius.center} ${x + markRadius.center},${y} ${x},${y + markRadius.center} ${x - markRadius.center},${y}`}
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
              <Ring key={id} at={positionOf(id)} className="text-foreground" data-found={id} />
            ))}
          </Plane>
          <p data-run-text={run.probes}>
            {t(run.missed.length === 0 ? 'figures.ivfflat.runAll' : 'figures.ivfflat.runMissed', {
              probes: integer(run.probes),
              lists: listNames(run.lists),
              found: and(run.found),
              missed: and(run.missed),
              recall: measured(run.recall),
              comparisons: integer(run.comparisons),
              centers: integer(ivfflat.centers.length),
              query: name('puppy'),
            })}
          </p>
        </div>
      ))}
    </Figure>
  )
}
