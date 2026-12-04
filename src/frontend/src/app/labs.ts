import { Binary, Compass, Database, Scissors, Table2, type LucideIcon } from 'lucide-react'

export interface LabEntry {
  /** Translation keys home.labs.items.<id>.* and nav.<id> in the common namespace. */
  id: 'chunking' | 'tokenization' | 'vectorization' | 'textEmbeddings' | 'vectorDatabase'
  path: string
  icon: LucideIcon
  /**
   * A hidden lab has no menu entry, home page card or route. Its page, API, translations and tests stay in the
   * repository, so it can be shown again by removing this property.
   */
  hidden?: true
}

const allLabs: readonly LabEntry[] = [
  { id: 'chunking', path: '/labs/chunking', icon: Scissors },
  { id: 'vectorization', path: '/labs/vectorization', icon: Table2 },
  { id: 'textEmbeddings', path: '/labs/text-embeddings', icon: Compass },
  { id: 'vectorDatabase', path: '/labs/vector-database', icon: Database },
  // LAB-XXX has no position in the learning path yet (docs/roadmap.md, "Renumbering of 2026-12-01").
  { id: 'tokenization', path: '/labs/tokenization', icon: Binary, hidden: true },
]

/** The visible labs, in order: the single list used by the side menu, the home page and the routes. */
export const labs = allLabs.filter((lab) => !lab.hidden)
