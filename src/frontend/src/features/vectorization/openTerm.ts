import { createContext, useContext } from 'react'

/** Which term's details are open. There is only one value, so two details are never open at the same time. */
interface OpenTerm {
  /** The term whose details are shown, or null. */
  openId: string | null
  /** A term that received the keyboard focus, a click or a tap. */
  select: (id: string) => void
  /** Radix asked to open (pointer or focus) or close (pointer left, Esc, scroll) the details of a term. */
  setHovered: (id: string, open: boolean) => void
  /** The pointer left the table: closes details opened by hover, but not those of the selected term. */
  clearHovered: () => void
  /** Closes the details, however they were opened. */
  clear: () => void
}

export const OpenTermContext = createContext<OpenTerm | null>(null)

export function useOpenTerm(): OpenTerm {
  const value = useContext(OpenTermContext)
  if (value === null) throw new Error('useOpenTerm must be used inside OpenTermProvider')
  return value
}

export const isTermButton = (target: EventTarget | null) =>
  target instanceof Element && target.closest('[data-term-button]') !== null

export const isTermTooltip = (target: EventTarget | null) =>
  target instanceof Element && target.closest('[data-term-tooltip]') !== null
