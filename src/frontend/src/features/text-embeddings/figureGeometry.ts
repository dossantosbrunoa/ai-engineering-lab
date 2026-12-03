// Turns the data coordinates of the About figures into drawing positions. Presentation only: it never
// calculates a vector or a similarity, which come from aboutExamples.json.

/** A plane in data units. y grows upwards, as in mathematics; the SVG and CSS y axis grows downwards. */
export interface Plane {
  minX: number
  maxX: number
  minY: number
  maxY: number
}

export const width = (plane: Plane) => plane.maxX - plane.minX
export const height = (plane: Plane) => plane.maxY - plane.minY

/** Data units → SVG units (100 per data unit, y inverted). */
export const svgPoint = ([x, y]: readonly [number, number]) => ({ x: x * 100, y: -y * 100 })

/** Data units → position inside the drawing, in percent of its width and height (y inverted). */
export function planePosition(plane: Plane, [x, y]: readonly [number, number]) {
  return { left: ((x - plane.minX) / width(plane)) * 100, top: ((plane.maxY - y) / height(plane)) * 100 }
}

/** The plane of figure 2, wide enough on the right for the word labels. */
export const vectorSpacePlane: Plane = { minX: -0.2, maxX: 1.5, minY: -0.65, maxY: 1.05 }

/** The plane of each panel of figure 3. */
export const anglePlane: Plane = { minX: -1.4, maxX: 1.4, minY: -0.35, maxY: 1.3 }
