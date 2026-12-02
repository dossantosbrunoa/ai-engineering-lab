import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { TooltipProvider } from '@/components/ui/tooltip'
import { isTermButton, isTermTooltip, OpenTermContext } from '../openTerm'

/**
 * Keeps the open term of the table. The page controls it instead of Radix alone, because Radix tooltips
 * ignore touch and do not open on a focus that comes from a click.
 *
 * The hovered term wins while the pointer is on it; otherwise the selected one (keyboard focus, click or
 * tap) is shown.
 */
export function OpenTermProvider({ children }: { children: ReactNode }) {
  const [selected, setSelected] = useState<string | null>(null)
  const [hovered, setHoveredId] = useState<string | null>(null)

  const select = useCallback((id: string) => {
    // The keyboard, a click or a tap takes over from a pointer that is resting on another term.
    setHoveredId((current) => (current === id ? current : null))
    setSelected(id)
  }, [])

  const setHovered = useCallback((id: string, open: boolean) => {
    setHoveredId((current) => (open ? id : current === id ? null : current))
  }, [])

  const clearHovered = useCallback(() => setHoveredId(null), [])

  const clear = useCallback(() => {
    setSelected(null)
    setHoveredId(null)
  }, [])

  // A click or tap outside the terms and their details closes them. Touch browsers often keep the focus when
  // an empty area is tapped, so the focus alone is not enough. A swipe to scroll does not produce a click.
  useEffect(() => {
    function onClick(event: MouseEvent) {
      if (!isTermButton(event.target) && !isTermTooltip(event.target)) clear()
    }
    document.addEventListener('click', onClick, true)
    return () => document.removeEventListener('click', onClick, true)
  }, [clear])

  const value = useMemo(
    () => ({ openId: hovered ?? selected, select, setHovered, clearHovered, clear }),
    [hovered, selected, select, setHovered, clearHovered, clear],
  )

  return (
    <OpenTermContext value={value}>
      <TooltipProvider delayDuration={150}>{children}</TooltipProvider>
    </OpenTermContext>
  )
}
