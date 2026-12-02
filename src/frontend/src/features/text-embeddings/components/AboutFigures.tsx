import type { CSSProperties, ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { angleExamples, wordVectors, type ExampleWord } from '../aboutExamples'
import { useLocaleFormat } from '../format'
import { anglePlane, height, planePosition, svgPoint, vectorSpacePlane, width, type Plane } from '../figureGeometry'

// The three figures of the About text. Their values come from aboutExamples.json, which a backend test checks;
// this file only displays them and turns coordinates into drawing positions. The drawings are inline SVG and
// hidden from screen readers; every word, number and caption is real HTML text at the body size, so it is
// translated, readable on a phone and never scaled down with the drawing. Nothing here can receive focus.

function Figure({ caption, children, name }: { caption: string; children: ReactNode; name: string }) {
  const { t } = useTranslation('textEmbeddings')
  return (
    <figure className="space-y-3 rounded-md border p-4" data-figure={name}>
      {children}
      <figcaption>
        <strong>{t('figures.fixedExample')}</strong> {caption}
      </figcaption>
    </figure>
  )
}

/** The drawing area: as wide as the figure allows, with the plane's proportions, so both axes have the same scale. */
function PlaneArea({ plane, maxWidth, children }: { plane: Plane; maxWidth: string; children: ReactNode }) {
  return (
    <div
      className="relative mx-auto w-full"
      style={{ maxWidth, aspectRatio: `${width(plane)} / ${height(plane)}` }}
      data-plane=""
    >
      {children}
    </div>
  )
}

function PlaneSvg({ plane, children }: { plane: Plane; children: ReactNode }) {
  return (
    <svg
      aria-hidden="true"
      focusable="false"
      className="absolute inset-0 size-full overflow-visible"
      viewBox={`${plane.minX * 100} ${-plane.maxY * 100} ${width(plane) * 100} ${height(plane) * 100}`}
    >
      {children}
    </svg>
  )
}

// The arrowhead, in SVG units: as long as 0.07 data units and as wide as 0.05.
const headLength = 7
const headHalfWidth = 2.5

/** A line from `from` to `to` with an arrowhead at `to`, both in the color of `className` (currentColor). */
function Arrow({ from = [0, 0], to, className }: { from?: readonly [number, number]; to: readonly [number, number]; className?: string }) {
  const start = svgPoint(from)
  const end = svgPoint(to)
  const length = Math.hypot(end.x - start.x, end.y - start.y)
  const ux = (end.x - start.x) / length
  const uy = (end.y - start.y) / length
  const base = { x: end.x - ux * headLength, y: end.y - uy * headLength }
  const head = [
    `${end.x},${end.y}`,
    `${base.x - uy * headHalfWidth},${base.y + ux * headHalfWidth}`,
    `${base.x + uy * headHalfWidth},${base.y - ux * headHalfWidth}`,
  ].join(' ')
  return (
    <g className={className}>
      <line x1={start.x} y1={start.y} x2={base.x} y2={base.y} stroke="currentColor" strokeWidth={1.6} vectorEffect="non-scaling-stroke" />
      <polygon points={head} fill="currentColor" />
    </g>
  )
}

/** A label positioned over the drawing. `shift` moves it relative to its anchor point, e.g. to sit above it. */
function PlaneLabel({
  plane,
  at,
  shift,
  children,
  ...data
}: {
  plane: Plane
  at: readonly [number, number]
  shift: string
  children: ReactNode
} & Record<`data-${string}`, string>) {
  const { left, top } = planePosition(plane, at)
  const style: CSSProperties = { left: `${left}%`, top: `${top}%`, transform: shift }
  return (
    <span className="absolute leading-tight whitespace-nowrap" style={style} {...data}>
      {children}
    </span>
  )
}

// ---- Figure 1 ----

/** Each word passes separately through the same model and gets its own vector. */
export function TextToEmbeddingsFigure() {
  const { t } = useTranslation('textEmbeddings')
  const { example } = useLocaleFormat()

  return (
    <Figure caption={t('figures.textToEmbeddings.caption')} name="text-to-embeddings">
      <table className="mx-auto border-separate border-spacing-x-2 border-spacing-y-1.5">
        <thead>
          <tr>
            <th scope="col" className="text-left font-medium">
              {t('figures.textToEmbeddings.word')}
            </th>
            <th scope="col" className="text-center font-medium">
              {t('figures.textToEmbeddings.model')}
            </th>
            <th scope="col" className="text-center font-medium">
              {t('figures.textToEmbeddings.vector')}
            </th>
          </tr>
        </thead>
        <tbody>
          {wordVectors.map(({ id, vector }) => (
            <tr key={id} data-word={id}>
              <th scope="row" className="text-left font-normal">
                {t(`figures.words.${id}`)}
              </th>
              <td className="text-center">
                {/* One arrow per word: the model is applied to each word on its own. */}
                <svg aria-hidden="true" focusable="false" viewBox="0 0 48 12" className="mx-auto h-3 w-12 text-muted-foreground">
                  <line x1="0" y1="6" x2="44" y2="6" stroke="currentColor" strokeWidth="1.5" />
                  <path d="M 40 2 L 47 6 L 40 10 z" fill="currentColor" />
                </svg>
                <span className="sr-only">{t('figures.textToEmbeddings.arrow')}</span>
              </td>
              <td>
                <span className="inline-flex gap-1.5" data-vector="">
                  {vector.map((value, dimension) => (
                    <span key={dimension} className="min-w-12 rounded-md border border-foreground/40 px-1.5 text-center tabular-nums">
                      {example(value)}
                    </span>
                  ))}
                </span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </Figure>
  )
}

// ---- Figure 2 ----


// Where each word's label goes, in data units, and how it sits around that point. Presentation only: the
// vectors themselves come from the fixture. Dog and Hound are very close, so their labels are moved apart and
// joined to their arrows by a thin line.
const wordLabels: Record<ExampleWord, { at: [number, number]; shift: string; leader: boolean }> = {
  dog: { at: [0.95, 0.45], shift: 'translate(0, -50%)', leader: true },
  hound: { at: [0.95, 0.8], shift: 'translate(0, -50%)', leader: true },
  cat: { at: [0.6, 0.85], shift: 'translate(-50%, -100%)', leader: false },
  computer: { at: [0.93, -0.5], shift: 'translate(0, -50%)', leader: false },
}

export function VectorSpaceFigure() {
  const { t } = useTranslation('textEmbeddings')
  const plane = vectorSpacePlane

  return (
    <Figure caption={t('figures.vectorSpace.caption')} name="vector-space">
      <PlaneArea plane={plane} maxWidth="26rem">
        <PlaneSvg plane={plane}>
          <>
              <g className="text-muted-foreground">
                <Arrow from={[plane.minX, 0]} to={[plane.maxX, 0]} />
                <Arrow from={[0, plane.minY]} to={[0, plane.maxY]} />
              </g>
              {wordVectors.map(({ id, vector }) => {
                const label = wordLabels[id]
                const tip = svgPoint(vector)
                const end = svgPoint([label.at[0] - 0.02, label.at[1]])
                return (
                  <g key={id} data-arrow={id} data-x={vector[0]} data-y={vector[1]}>
                    <Arrow to={vector} className={id === 'computer' ? 'text-chart-3' : 'text-chart-1'} />
                    {label.leader ? (
                      <line
                        x1={tip.x}
                        y1={tip.y}
                        x2={end.x}
                        y2={end.y}
                        className="text-muted-foreground"
                        stroke="currentColor"
                        strokeWidth={1}
                        strokeDasharray="3 3"
                        vectorEffect="non-scaling-stroke"
                      />
                    ) : null}
                  </g>
                )
              })}
          </>
        </PlaneSvg>
        {wordVectors.map(({ id }) => (
          <PlaneLabel key={id} plane={plane} at={wordLabels[id].at} shift={wordLabels[id].shift} data-label={id}>
            {t(`figures.words.${id}`)}
          </PlaneLabel>
        ))}
        <PlaneLabel plane={plane} at={[plane.maxX, 0]} shift="translate(-100%, 0.25rem)" data-label="dimension-1">
          {t('figures.vectorSpace.dimension1')}
        </PlaneLabel>
        {/* Written upwards along the vertical axis, so it does not cover the arrows. */}
        <PlaneLabel plane={plane} at={[0, 0.45]} shift="translate(-100%, -50%) translateX(-0.25rem)" data-label="dimension-2">
          <span className="[writing-mode:vertical-rl] rotate-180 inline-block">{t('figures.vectorSpace.dimension2')}</span>
        </PlaneLabel>
      </PlaneArea>
    </Figure>
  )
}

// ---- Figure 3 ----


const arcRadius = 0.3

/** The arc that marks the angle, from vector A (on the horizontal axis) to B, counterclockwise. */
function angleArc(degrees: number) {
  const radians = (degrees * Math.PI) / 180
  const start = svgPoint([arcRadius, 0])
  const end = svgPoint([arcRadius * Math.cos(radians), arcRadius * Math.sin(radians)])
  return `M ${start.x} ${start.y} A ${arcRadius * 100} ${arcRadius * 100} 0 0 0 ${end.x} ${end.y}`
}

export function CosineSimilarityFigure() {
  const { t } = useTranslation('textEmbeddings')
  const { integer, twoDecimals } = useLocaleFormat()
  const plane = anglePlane

  return (
    <Figure caption={t('figures.cosine.caption')} name="cosine-similarity">
      <div className="@container">
        <ul className="grid gap-4 @min-[36rem]:grid-cols-3">
          {angleExamples.map(({ degrees, a, b, similarity }) => (
            <li key={degrees} className="mx-auto w-full max-w-64 space-y-2" data-angle={degrees}>
              <PlaneArea plane={plane} maxWidth="16rem">
                <PlaneSvg plane={plane}>
                    <>
                      <path d={angleArc(degrees)} fill="none" stroke="currentColor" strokeWidth={1.2} vectorEffect="non-scaling-stroke" className="text-muted-foreground" />
                      <g data-vector="a" data-x={a[0]} data-y={a[1]}>
                        <Arrow to={a} className="text-chart-1" />
                      </g>
                      <g data-vector="b" data-x={b[0]} data-y={b[1]}>
                        <Arrow to={b} className="text-chart-4" />
                      </g>
                    </>
                </PlaneSvg>
                {/* Just beyond the tip of each arrow. */}
                <PlaneLabel plane={plane} at={[a[0] * 1.15, a[1] * 1.15 - 0.12]} shift="translate(-50%, -50%)" data-label="a">
                  A
                </PlaneLabel>
                <PlaneLabel plane={plane} at={[b[0] * 1.15, b[1] * 1.15 + (degrees === 15 ? 0.08 : 0)]} shift="translate(-50%, -50%)" data-label="b">
                  B
                </PlaneLabel>
              </PlaneArea>
              <dl className="grid grid-cols-[auto_auto] justify-center gap-x-2">
                <dt>{t('figures.cosine.angle')}</dt>
                <dd className="tabular-nums" data-value="angle">
                  {integer(degrees)}°
                </dd>
                <dt>{t('figures.cosine.similarity')}</dt>
                <dd className="font-medium tabular-nums" data-value="similarity">
                  {twoDecimals(similarity)}
                </dd>
              </dl>
            </li>
          ))}
        </ul>
      </div>
    </Figure>
  )
}
