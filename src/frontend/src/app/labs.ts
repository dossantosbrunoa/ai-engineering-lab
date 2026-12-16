import { Binary, Compass, Layers, Database, Merge, MessageSquareText, Scissors, Table2, type LucideIcon } from 'lucide-react'

/** Translation keys modules.<id>.* in the common namespace. */
export type ModuleId = 'informationRetrieval' | 'languageModelFoundations'

export interface ModuleEntry {
  id: ModuleId
  /** An upcoming module is listed on the home page with its description only: it has no labs, links or routes yet. */
  upcoming?: true
}

/**
 * Thematic modules, in order (docs/roadmap.md, "Modules"). They group the learning path only: they have no routes
 * and do not affect release versions. A module's labs come from its labs' `module` property, so there is still one
 * list of labs.
 */
export const modules: readonly ModuleEntry[] = [
  { id: 'informationRetrieval' },
  { id: 'languageModelFoundations' },
]

export interface LabEntry {
  /** Translation keys home.labs.items.<id>.* and nav.<id> in the common namespace. */
  id: 'chunking' | 'tokenization' | 'vectorization' | 'textEmbeddings' | 'vectorSearch' | 'hybridSearch' | 'tokenEmbeddings' | 'languageModelInference'
  path: string
  icon: LucideIcon
  /** The module the lab belongs to. A hidden lab has none until it has a position in the learning path. */
  module?: ModuleId
  /**
   * A hidden lab has no menu entry, home page card or route. Its page, API, translations and tests stay in the
   * repository, so it can be shown again by removing this property.
   */
  hidden?: true
}

const allLabs: readonly LabEntry[] = [
  { id: 'chunking', module: 'informationRetrieval', path: '/labs/chunking', icon: Scissors },
  { id: 'vectorization', module: 'informationRetrieval', path: '/labs/vectorization', icon: Table2 },
  { id: 'textEmbeddings', module: 'informationRetrieval', path: '/labs/text-embeddings', icon: Compass },
  { id: 'vectorSearch', module: 'informationRetrieval', path: '/labs/vector-search', icon: Database },
  { id: 'hybridSearch', module: 'informationRetrieval', path: '/labs/hybrid-search', icon: Merge },
  // LAB-006, hidden as LAB-XXX from 2026-12-01 to 2026-12-12 (docs/roadmap.md, "Renumbering of 2026-12-12").
  { id: 'tokenization', module: 'languageModelFoundations', path: '/labs/tokenization', icon: Binary },
  // LAB-007 (docs/labs/LAB-007-token-embeddings-contextualization.md).
  { id: 'tokenEmbeddings', module: 'languageModelFoundations', path: '/labs/token-embeddings', icon: Layers },
  // LAB-008 (docs/labs/LAB-008-language-model-inference.md).
  { id: 'languageModelInference', module: 'languageModelFoundations', path: '/labs/language-model-inference', icon: MessageSquareText },
]

/** The visible labs, in order: the single list used by the side menu, the home page and the routes. */
export const labs = allLabs.filter((lab) => !lab.hidden)

/** Every module with its visible labs, in the order of `labs`. Used by the side menu and the home page. */
export const modulesWithLabs = modules.map((module) => ({
  ...module,
  labs: labs.filter((lab) => lab.module === module.id),
}))
