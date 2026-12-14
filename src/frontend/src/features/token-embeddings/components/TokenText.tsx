import { Fragment } from 'react'

// LAB-006's display convention, in this feature's own copy (features do not import each other): spaces, tabs and line
// breaks get visible markers, and a token that holds only part of a character is shown as ⋯. The value is never changed.
const markers: Record<string, string> = { ' ': '·', '\n': '↵', '\r': '␍', '\t': '→' }

export function TokenText({ value }: { value: string | null }) {
  if (value === null) return <span aria-hidden="true">⋯</span>
  return (
    <>
      {Array.from(value).map((char, i) =>
        markers[char] ? (
          // slate-600 keeps at least 4.5:1 on the boxes' backgrounds.
          <span key={i} className="text-slate-600">
            {markers[char]}
          </span>
        ) : (
          <Fragment key={i}>{char}</Fragment>
        ),
      )}
    </>
  )
}
