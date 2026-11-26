import { Binary, Scissors, type LucideIcon } from 'lucide-react'

export interface LabEntry {
  /** Translation keys home.labs.items.<id>.* and nav.<id> in the common namespace. */
  id: 'chunking' | 'tokenization'
  path: string
  icon: LucideIcon
}

// Single list used by the side menu and the home page.
export const labs: readonly LabEntry[] = [
  { id: 'chunking', path: '/labs/chunking', icon: Scissors },
  { id: 'tokenization', path: '/labs/tokenization', icon: Binary },
]
