// Where each name of the About figures sits around its point, per drawing. Presentation only: the values of the
// figures come from aboutExamples.json. The sides were chosen so that no line, arrow, ellipse, point, ring or other
// name crosses a name at any drawing width between 32rem and 40rem (the drawing never gets narrower: it scrolls
// instead); figureLabels.test.ts checks this with an estimate of the size of each name in both languages.
import labels from './figureLabels.json'

export const labelSides = ['right', 'left', 'above', 'below', 'above-right', 'above-left', 'below-right', 'below-left'] as const
export type LabelSide = (typeof labelSides)[number]

export type FigureLabels = Record<'exact' | 'layer-2' | 'layer-1' | 'layer-0' | 'ivfflat', Record<string, LabelSide>>

export const figureLabels = labels as FigureLabels

/**
 * The radius of each mark a name belongs to, in plane units (the drawing is 110 units wide): a point, a ring around a
 * point (a neighbor found, or where the HNSW search starts) and the center of an IVFFlat list. Marks are drawn in
 * plane units, so they grow with the drawing; a name keeps its distance from the edge of its own mark.
 */
export const markRadius = { dot: 1.3, ring: 2.6, center: 2 } as const
export type Mark = keyof typeof markRadius

/** Half the width of the ring's line (2 px, which does not scale), in rem. */
export const ringStrokeRem = 1 / 16

/** The free space between the edge of a mark and its name, in rem. */
export const labelClearance = 0.3

/** The distance from a point to its name: the mark's radius (as a share of the drawing's width) plus the clearance. */
export function labelGap(mark: Mark, planeWidth: number): string {
  const radius = `${((markRadius[mark] / planeWidth) * 100).toFixed(3)}cqw`
  const extra = labelClearance + (mark === 'ring' ? ringStrokeRem : 0)
  return `(${radius} + ${extra}rem)`
}

/** The CSS transform that puts a name, anchored at its point, on the given side, `gap` away from it. */
export function labelTransform(side: LabelSide, gap: string): string {
  const along = `calc${gap}`
  const diagonal = `calc(${gap} * 0.7)`
  switch (side) {
    case 'right':
      return `translate(${along}, -50%)`
    case 'left':
      return `translate(calc(-100% - ${gap}), -50%)`
    case 'above':
      return `translate(-50%, calc(-100% - ${gap}))`
    case 'below':
      return `translate(-50%, ${along})`
    case 'above-right':
      return `translate(${diagonal}, calc(-100% - ${diagonal}))`
    case 'above-left':
      return `translate(calc(-100% - ${diagonal}), calc(-100% - ${diagonal}))`
    case 'below-right':
      return `translate(${diagonal}, ${diagonal})`
    case 'below-left':
      return `translate(calc(-100% - ${diagonal}), ${diagonal})`
  }
}
