import { describe, expect, it } from 'vitest'
import enUS from '@/i18n/locales/en-US/vectorDatabase.json'
import ptBR from '@/i18n/locales/pt-BR/vectorDatabase.json'
import { aboutExamples, type ExampleWord, type Point } from './aboutExamples'
import { figureLabels, labelClearance, labelSides, markRadius, ringStrokeRem, type FigureLabels, type LabelSide, type Mark } from './figureLabels'

// The test browser cannot measure text, so this checks the drawings with an estimate: each name is a box as wide as
// its longest translation (0.52rem per character, 0.58rem when bold) and 1.3rem high, plus a margin, placed as the
// page places it: outside its own mark (point, ring or list center), at the mark's radius plus the clearance. At every
// drawing width the page allows (32rem to 40rem), no line, arrow, ellipse outline, point, ring or other name may touch
// that box, and the box must stay inside the drawing. It is an estimate: the maintainer's visual check remains
// necessary.

const { plane, query, words, hnsw, ivfflat } = aboutExamples
const width = plane.maxX - plane.minX
const widths = [32, 34, 36, 38, 40]
const charWidth = 0.52
const boldCharWidth = 0.58
const lineHeight = 1.3
const margin = 0.1

type Box = [number, number, number, number]
type Segment = [Point, Point]

const position = (id: ExampleWord) => words.find((word) => word.id === id)!.position
const longest = (...texts: string[]) => Math.max(...texts.map((text) => [...text].length))
const wordChars = (id: ExampleWord) => longest(enUS.figures.words[id], ptBR.figures.words[id])
const listChars = (list: number) =>
  longest(enUS.figures.ivfflat.listName.replace('{{list}}', String(list)), ptBR.figures.ivfflat.listName.replace('{{list}}', String(list)))

/** The box of a name in data units (y up), for a drawing `rem` wide. */
function box(anchor: Point, side: LabelSide, chars: number, rem: number, mark: Mark, bold = false): Box {
  const unit = width / rem
  const w = chars * (bold ? boldCharWidth : charWidth) * unit
  const h = lineHeight * unit
  const g = markRadius[mark] + (labelClearance + (mark === 'ring' ? ringStrokeRem : 0)) * unit
  const d = g * 0.7
  const [x, y] = anchor
  const corner: Record<LabelSide, Point> = {
    right: [x + g, y - h / 2],
    left: [x - g - w, y - h / 2],
    above: [x - w / 2, y + g],
    below: [x - w / 2, y - g - h],
    'above-right': [x + d, y + d],
    'above-left': [x - d - w, y + d],
    'below-right': [x + d, y - d - h],
    'below-left': [x - d - w, y - d - h],
  }
  const [x0, y0] = corner[side]
  const m = margin * unit
  return [x0 - m, y0 - m, x0 + w + m, y0 + h + m]
}

/** Whether a segment touches a box (Liang–Barsky clipping). */
function crosses([x0, y0, x1, y1]: Box, [a, b]: Segment): boolean {
  const dx = b[0] - a[0]
  const dy = b[1] - a[1]
  let t0 = 0
  let t1 = 1
  for (const [p, q] of [
    [-dx, a[0] - x0],
    [dx, x1 - a[0]],
    [-dy, a[1] - y0],
    [dy, y1 - a[1]],
  ] as const) {
    if (p === 0) {
      if (q < 0) return false
    } else {
      const t = q / p
      if (p < 0) t0 = Math.max(t0, t)
      else t1 = Math.min(t1, t)
      if (t0 > t1) return false
    }
  }
  return true
}

const overlaps = (a: Box, b: Box) => !(a[2] <= b[0] || b[2] <= a[0] || a[3] <= b[1] || b[3] <= a[1])

/** A ring with its line width (2 px), as the outer edge of the drawn circle. */
const ring = (center: Point, rem: number): Segment[] => {
  const r = markRadius.ring + ringStrokeRem * (width / rem)
  return ellipse(center, [r, r])
}

function ellipse([cx, cy]: Point, [rx, ry]: Point): Segment[] {
  const points: Point[] = Array.from({ length: 73 }, (_, i) => [cx + rx * Math.cos((2 * Math.PI * i) / 72), cy + ry * Math.sin((2 * Math.PI * i) / 72)])
  return points.slice(1).map((point, i) => [points[i]!, point])
}

/** A point drawn as a small cross of two segments, so a name cannot cover it. */
const dot = ([x, y]: Point, r: number): Segment[] => [
  [[x - r, y], [x + r, y]],
  [[x, y - r], [x, y + r]],
]

interface Drawing {
  /** The entry of figureLabels.json with the sides of its names (the two IVFFlat drawings share one). */
  sides: keyof FigureLabels
  labels: Array<{ id: string; at: Point; chars: number; mark: Mark; bold?: boolean }>
  segments: Segment[]
  points: Point[]
  /** The words drawn with a ring. */
  rings: readonly ExampleWord[]
}

const wordLabels = (ids: readonly ExampleWord[], rings: readonly ExampleWord[] = []) =>
  ids.map((id) => ({ id, at: position(id), chars: wordChars(id), mark: (rings.includes(id) ? 'ring' : 'dot') as Mark }))
const allIds = words.map((word) => word.id)
const allPoints = [...words.map((word) => word.position), query.position]

const found = aboutExamples.exact.order.slice(0, aboutExamples.k)
const ivfflatDrawing = (run: (typeof ivfflat.runs)[number]): Drawing => ({
  sides: 'ivfflat',
  labels: [
    ...wordLabels(allIds, run.found),
    ...ivfflat.centers.map((center) => ({ id: `list-${center.list}`, at: center.position, chars: listChars(center.list), mark: 'center' as Mark, bold: true })),
  ],
  segments: [
    ...ivfflat.centers.map((center) => [query.position, center.position] as Segment),
    ...ivfflat.centers.flatMap((center) => ellipse(center.position, center.radius)),
  ],
  points: [...allPoints, ...ivfflat.centers.map((center) => center.position)],
  rings: run.found,
})

const drawings: Record<string, Drawing> = {
  exact: { sides: 'exact', labels: wordLabels(allIds, found), segments: allIds.map((id) => [query.position, position(id)]), points: allPoints, rings: found },
  ...Object.fromEntries(
    hnsw.links.map((links) => {
      const start = hnsw.steps.find((step) => step.layer === links.layer)!.path[0]!
      return [
        `layer-${links.layer}`,
        {
          sides: `layer-${links.layer}` as keyof FigureLabels,
          labels: wordLabels(words.filter((word) => word.layer >= links.layer).map((word) => word.id), [start]),
          // The arrows of the search follow links, so the links cover them.
          segments: links.pairs.map(([a, b]) => [position(a), position(b)] as Segment),
          points: allPoints,
          rings: [start],
        } satisfies Drawing,
      ]
    }),
  ),
  ...Object.fromEntries(ivfflat.runs.map((run) => [`ivfflat-${run.probes}`, ivfflatDrawing(run)])),
}

describe('About figure labels', () => {
  it('gives every name of every drawing a valid side', () => {
    for (const drawing of Object.values(drawings)) {
      const sides = figureLabels[drawing.sides]
      expect(Object.keys(sides).sort()).toEqual(drawing.labels.map((label) => label.id).sort())
      for (const side of Object.values(sides)) expect(labelSides).toContain(side)
    }
  })

  it.each(Object.keys(drawings))('keeps every name of the %s drawing clear of lines, points, rings and other names', (name) => {
    const drawing = drawings[name]!
    const sides = figureLabels[drawing.sides]
    for (const rem of widths) {
      const rings = drawing.rings.flatMap((id) => ring(position(id), rem))
      const boxes = drawing.labels.map((label) => ({ ...label, box: box(label.at, sides[label.id]!, label.chars, rem, label.mark, label.bold) }))
      for (const label of boxes) {
        const [x0, y0, x1, y1] = label.box
        expect(x0 >= 0 && y0 >= 0 && x1 <= width && y1 <= plane.maxY - plane.minY, `${label.id} leaves the ${rem}rem drawing`).toBe(true)
        for (const segment of drawing.segments) expect(crosses(label.box, segment), `a line crosses ${label.id} at ${rem}rem`).toBe(false)
        for (const segment of rings) expect(crosses(label.box, segment), `a ring touches ${label.id} at ${rem}rem`).toBe(false)
        for (const point of drawing.points) {
          if (point === label.at) continue
          for (const segment of dot(point, 1.8)) expect(crosses(label.box, segment), `a point is under ${label.id} at ${rem}rem`).toBe(false)
        }
        for (const other of boxes) {
          if (other !== label) expect(overlaps(label.box, other.box), `${label.id} and ${other.id} overlap at ${rem}rem`).toBe(false)
        }
      }
    }
  })
})
